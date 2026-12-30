#!/usr/bin/env perl
# PreToolUse hook: stops git commands that break the working agreement before they run.
#   - commit or push directly to main
#   - push --force (in any form), --no-verify, reset --hard
#   - a commit title that is not a Conventional Commit or is longer than 72 characters
# Exit code 2 blocks the command and sends the reason to the agent.
#
# It catches mistakes, not intent: aliases, variables and scripts can hide a git command from it.
# Branch protection on GitHub is the real protection for main.
#
# Perl, because it ships with Git for Windows and can parse JSON; jq would be one more thing to install.
use strict;
use warnings;
use Encode qw(decode encode);

my $PROTECTED = 'main';
my $TYPES     = 'feat|fix|refactor|test|docs|build|chore';
my $MAX_TITLE = 72;

our ($is_powershell, $dir);    # Changed with local, for git -C and nested commands.
my ($project_dir, $project_repo, %branch, @bodies);

# An unexpected error must not block work, and die can exit with 2, which would. JSON::PP is loaded
# inside main for the same reason: some systems install Perl without it.
eval { main(); 1 } or do { print STDERR "Git guard failed: $@"; exit 1 };
exit 0;

sub main {
    binmode STDIN;
    require JSON::PP;
    my $input = JSON::PP::decode_json(do { local $/; <STDIN> });
    my $command = $input->{tool_input}{command} // '';
    return unless $command =~ /\bgit\b/i;

    binmode STDERR, ':encoding(UTF-8)';
    $is_powershell = ($input->{tool_name} // '') eq 'PowerShell';
    $dir           = $input->{cwd} // '.';
    $project_dir   = $ENV{CLAUDE_PROJECT_DIR} // $dir;
    $project_repo  = repository($project_dir);
    check_command($command);
}

sub block {
    my ($reason) = @_;
    print STDERR "Blocked by the git guard: $reason\n",
        "Do not work around this. If the user really wants it, ask them to run the command themselves.\n";
    exit 2;
}

# --- Rules ---------------------------------------------------------------------------------------

sub check_command {
    my ($command) = @_;
    for my $words (split_command($command)) {
        my @words = @$words;

        # Skip what can stand in front of a command: keywords, wrappers and assignments.
        shift @words while @words && $words[0] =~
            /^(?:if|then|else|elif|do|while|until|!|time|env|command|exec|sudo|=|\$[\w:]+|\w+=.*)$/s;
        next unless @words;

        my $program = lc shift @words;
        $program =~ s{^.*[/\\]}{};
        $program =~ s{\.exe$}{};

        if ($program =~ /^(?:cd|pushd|set-location)$/) {
            my ($target) = grep { !/^-/ } @words;
            $dir = resolve($target) if defined $target;
        }
        elsif ($program =~ /^(?:bash|sh|powershell|pwsh)$/) {
            for my $i (0 .. $#words - 1) {
                next unless $words[$i] =~ /^-(?:\w*c|command)$/i;
                local $is_powershell = $program =~ /^p/;
                check_command(expand($words[$i + 1]));
                last;
            }
        }
        elsif ($program eq 'git') {
            check_git(@words);
        }
    }
}

sub check_git {
    my @args = @_;
    local $dir = $dir;
    while (@args && $args[0] =~ /^-/) {
        my $option = shift @args;
        if    ($option eq '-C') { $dir = resolve(shift @args // '.') }
        elsif ($option =~ /^(?:-c|--git-dir|--work-tree|--namespace)$/) { shift @args }
    }
    my $subcommand = shift @args // return;

    # The rules belong to this project. A directory that cannot be resolved, such as cd "$SOME_DIR",
    # counts as this project, so its branch is the one to check.
    my $repository = repository($dir);
    $dir = $project_dir unless $repository;
    return if $repository && $project_repo && $repository ne $project_repo;

    if    ($subcommand eq 'commit') { check_commit(@args) }
    elsif ($subcommand eq 'push')   { check_push(@args) }
    elsif ($subcommand =~ /^(?:switch|checkout)$/) { follow_branch($subcommand, @args) }
    else {
        my @options = options(@args);
        block('git reset --hard discards uncommitted work. Use git stash or git restore on specific files.')
            if $subcommand eq 'reset' && grep { $_ eq '--hard' } @options;
        block_no_verify() if grep { $_ eq '--no-verify' } @options;
    }
}

sub check_commit {
    my @args = @_;
    my ($message, $file, $stdin);
    while (@args) {
        my $arg = shift @args;
        if ($arg eq '--') { last }
        elsif ($arg =~ /^\x02/)                { $stdin = expand($arg) }
        elsif ($arg eq '--no-verify')          { block_no_verify() }
        elsif ($arg =~ /^--message(?:=(.*))?$/s) { my $value = $1 // shift @args; $message //= $value }
        elsif ($arg =~ /^--file(?:=(.*))?$/s)    { $file = $1 // shift @args }
        elsif ($arg =~ /^--(?:author|date|template|reuse-message|reedit-message|fixup|squash|trailer|cleanup)$/) {
            shift @args;
        }
        elsif ($arg =~ /^-([^-].*)$/s) {
            # Short options can be combined: -am "message". In git commit, -n means --no-verify.
            my $letters = $1;
            while ($letters =~ s/^(.)//s) {
                my $letter = $1;
                block_no_verify() if $letter eq 'n';
                last if $letter =~ /[Su]/;
                next unless $letter =~ /[mFCct]/;
                my $value = length $letters ? $letters : shift @args;
                $message //= $value if $letter eq 'm';
                $file = $value if $letter eq 'F';
                last;
            }
        }
    }

    block("commits do not go directly to $PROTECTED. Create a branch first: git switch -c <type>/<name>")
        if current_branch() eq $PROTECTED;

    if (defined $file && !defined $message) {
        $message = $file eq '-' ? $stdin : read_file(resolve($file));
    }
    check_title(expand($message)) if defined $message;
}

sub check_title {
    my ($message) = @_;
    my ($title) = grep { /\S/ } split /\r?\n/, $message;
    return unless defined $title;
    $title =~ s/^\s+|\s+$//g;
    return if $title =~ /^[\$\x01\x02]/;    # Comes from a variable, so it is not known yet.

    block("the commit title is not a Conventional Commit: \"$title\"\n"
        . "Use type(scope): summary, with one of these types: " . join(', ', split /\|/, $TYPES) . '.')
        unless $title =~ /^(?:$TYPES)(?:\([a-z0-9][a-z0-9.-]*\))?!?: \S/;
    block('the commit title has ' . length($title) . " characters; the maximum is $MAX_TITLE.")
        if length $title > $MAX_TITLE;
}

sub check_push {
    my @args = @_;
    my (@positional, $only_tags);
    while (@args) {
        my $arg = shift @args;
        next if $arg =~ /^\x02/;
        if ($arg eq '--') { push @positional, @args; last }
        block('force push rewrites published history. Add a new commit instead.')
            if $arg =~ /^--force(?:-with-lease(?:=.*)?)?$/ || $arg =~ /^-[a-zA-Z]*f/ || $arg eq '--mirror';
        block_no_verify() if $arg eq '--no-verify';
        block("git push $arg includes $PROTECTED. Push your branch by name.") if $arg =~ /^--(?:all|branches)$/;
        $only_tags = 1 if $arg eq '--tags';
        if    ($arg =~ /^(?:-o|--push-option|--receive-pack|--exec)$/) { shift @args }
        elsif ($arg =~ /^--repo(?:=|$)/) { shift @args if $arg eq '--repo'; unshift @positional, 'repo' }
        elsif ($arg !~ /^-/) { push @positional, $arg }
    }

    my (undef, @refspecs) = @positional;
    return if !@refspecs && $only_tags;
    @refspecs = ('HEAD') unless @refspecs;
    while (@refspecs) {
        my $refspec = shift @refspecs;
        if ($refspec eq 'tag') { shift @refspecs; next }
        block('a refspec that starts with + is a force push. Add a new commit instead.') if $refspec =~ /^\+/;
        my $target = $refspec =~ /:(.+)$/ ? $1 : $refspec;
        $target = current_branch() if $target =~ /^(?:HEAD|@)$/;
        $target =~ s{^refs/heads/}{};
        block("changes reach $PROTECTED through a pull request. Push your own branch instead.")
            if $target eq $PROTECTED;
    }
}

sub block_no_verify {
    block('--no-verify skips the git hooks. Fix what the hook reports instead.');
}

# Remembers a branch change, so that "git switch -c x && git commit" is judged by the new branch.
sub follow_branch {
    my ($subcommand, @args) = @_;
    my $key = repository($dir);
    for my $i (0 .. $#args) {
        if ($args[$i] =~ /^(?:-[bBcC]|--create|--force-create|--orphan)$/) {
            $branch{$key} = $args[$i + 1] // '';
            return;
        }
    }
    return if grep { $_ eq '--' } @args;
    my ($name) = grep { !/^-./ } @args;
    return unless defined $name;
    # git checkout also takes files, which do not change the branch.
    $branch{$key} = $name
        if $subcommand eq 'switch' || $name eq '-' || length git('rev-parse', '--verify', '--quiet', "refs/heads/$name");
}

# --- Git and files -------------------------------------------------------------------------------

sub options {
    my @options;
    for (@_) { last if $_ eq '--'; push @options, $_ if /^-/ }
    return @options;
}

sub git {
    my @args = map { encode('UTF-8', $_) } '-C', $dir, @_;
    open my $saved, '>&', \*STDERR or return '';
    open STDERR, '>', '/dev/null';
    my $output = '';
    if (open my $pipe, '-|', 'git', @args) {
        local $/;
        $output = <$pipe> // '';
        close $pipe;
    }
    open STDERR, '>&', $saved;
    $output =~ s/\s+$//;
    return decode('UTF-8', $output);
}

# Worktrees of one repository share this directory.
sub repository {
    local $dir = shift;
    return lc git('rev-parse', '--path-format=absolute', '--git-common-dir');
}

sub current_branch {
    return $branch{ repository($dir) } // git('symbolic-ref', '--quiet', '--short', 'HEAD');
}

sub resolve {
    my ($path) = @_;
    $path =~ s/^~(?=\/|$)/$ENV{HOME} \/\/ '~'/e;
    return $path =~ m{^(?:[/\\]|[A-Za-z]:)} ? $path : "$dir/$path";
}

sub read_file {
    my ($path) = @_;
    open my $file, '<:encoding(UTF-8)', encode('UTF-8', $path) or return undef;
    local $/;
    my $content = <$file> // '';
    $content =~ s/^\x{FEFF}//;
    return $content;
}

# --- Command parsing -----------------------------------------------------------------------------

# Heredocs and here-strings are set aside first, because their text follows no quoting rules.
sub keep { push @bodies, $_[0]; return $#bodies }

sub expand {
    my ($text) = @_;
    $text =~ s/([\x01\x02])(\d+)\1/$bodies[$2]/g;
    return $text;
}

# Returns one list of words per simple command, with quotes removed and redirections left out.
sub split_command {
    my ($text) = @_;
    $text =~ s/\r\n/\n/g;
    if ($is_powershell) {
        $text =~ s/\@(['"])[ \t]*\n(.*?)\n?\1\@/"\x01" . keep($2) . "\x01"/gse;
    }
    else {
        $text =~ s/\$\(\s*cat\s+<<-?\s*(['"]?)(\w+)\1[ \t]*\n(.*?)\n?[ \t]*\2[ \t]*\n?\s*\)/"\x01" . keep($3) . "\x01"/gse;
        $text =~ s/(?<!<)<<-?[ \t]*(['"]?)(\w+)\1([^\n]*)\n(.*?)\n?^[ \t]*\2[ \t]*$/" \x02" . keep($4) . "\x02 $3"/gsme;
    }

    my $escape = $is_powershell ? '`' : '\\';
    my (@commands, @words, $word, $skip_next);
    my $end_word = sub {
        if (defined $word) {
            push @words, $word unless $skip_next || $word eq '--%';
            $skip_next = 0;
        }
        undef $word;
    };
    my $end_command = sub { $end_word->(); push @commands, [@words] if @words; @words = (); $skip_next = 0 };

    for ($text) {
        while ((pos // 0) < length) {
            if (/\G\Q$escape\E(.)/gcs) { $word = ($word // '') . $1 unless $1 eq "\n" }
            elsif (!$is_powershell && /\G\$'((?:[^'\\]|\\.)*)'/gcs) {
                my $quoted = $1;
                $quoted =~ s/\\(.)/$1 eq 'n' ? "\n" : $1/gse;
                $word = ($word // '') . $quoted;
            }
            elsif ($is_powershell && /\G'((?:[^']|'')*)'/gc) {
                my $quoted = $1;
                $quoted =~ s/''/'/g;
                $word = ($word // '') . $quoted;
            }
            elsif (/\G'([^']*)'/gc) { $word = ($word // '') . $1 }
            elsif ($is_powershell && /\G"((?:[^"`]|`.|"")*)"/gcs) {
                my $quoted = $1;
                $quoted =~ s/`(.)|"(")/defined $2 ? '"' : $1 eq 'n' ? "\n" : $1/gse;
                $word = ($word // '') . $quoted;
            }
            elsif (/\G"((?:[^"\\]|\\.)*)"/gcs) {
                my $quoted = $1;
                $quoted =~ s/\\(["\\\$`])/$1/g;
                $quoted =~ s/\\\n//g;
                $word = ($word // '') . $quoted;
            }
            elsif (/\G&?[<>][<>&|]*/gc) {
                undef $word if defined $word && $word =~ /^[\d*]$/;
                $end_word->();
                $skip_next = 1;
            }
            elsif (/\G[ \t]+/gc) { $end_word->() }
            elsif (!defined $word && /\G#[^\n]*/gc) { }
            elsif (!defined $word && /\G[{}](?=\s|;|$)/gc) { $end_command->() }
            elsif (/\G[;&|()\n]/gc || (!$is_powershell && /\G`/gc)) { $end_command->() }
            elsif (/\G(.)/gcs) { $word = ($word // '') . $1 }
        }
    }
    $end_command->();
    return @commands;
}
