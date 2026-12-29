#!/usr/bin/env bash
# Stop hook: builds the solution before the agent finishes, unless the code is the same as in the last
# successful build. Comparing content rather than git status also covers changes that were committed.
# Exit code 2 sends the errors back to the agent. It gets one attempt to fix them; if the build still
# fails, the hook warns the user instead, so the agent cannot loop. Tests are not run here: they need
# Docker and take longer.
set -uo pipefail

solution="JobHuntTracker.slnx"
input="$(cat)"

warn_user() {
  # The messages are fixed text without quotes, so they need no JSON escaping.
  printf '{"systemMessage": "%s"}\n' "$1"
  exit 0
}

cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0

files="$(git -c core.quotePath=false ls-files --cached --others --exclude-standard -- \
  '*.cs' '*.csproj' '*.props' '*.targets' '*.slnx' '*.editorconfig' 'global.json' |
  while IFS= read -r file; do [ -f "$file" ] && printf '%s\n' "$file"; done)"
[ -z "$files" ] && exit 0

# Taken before the build, so that an edit made during the build is not counted as built.
fingerprint="$({ printf '%s\n' "$files"; printf '%s\n' "$files" | git hash-object --stdin-paths 2>/dev/null; } |
  git hash-object --stdin)"
last_build="$(git rev-parse --git-path claude-last-successful-build)"
[ "$(cat "$last_build" 2>/dev/null)" = "$fingerprint" ] && exit 0

command -v dotnet >/dev/null || warn_user "Build check skipped: dotnet was not found."

# A full build, with restore: editors can leave a restore made by another SDK behind.
if output="$(dotnet build "$solution" --nologo --verbosity quiet 2>&1)"; then
  printf '%s\n' "$fingerprint" >"$last_build"
  exit 0
fi

errors="$(printf '%s\n' "$output" | tr -d '\r' | grep -E ': error |^error ' | sed -E 's/ \[[^]]*\]$//' | sort -u)"

# MSB3021 and MSB3027 mean that a running program, usually the API, holds the output files.
if [ -n "$errors" ] && ! printf '%s\n' "$errors" | grep -qvE 'MSB3021|MSB3027'; then
  warn_user "Build check skipped: a running program, probably the API, is locking the build output."
fi

if printf '%s' "$input" | grep -qE '"stop_hook_active"[[:space:]]*:[[:space:]]*true'; then
  warn_user "The build still fails after one attempt to fix it. Run dotnet build to see the errors."
fi

{
  echo "The build fails. Fix the cause in the code you changed; do not suppress rules or edit .editorconfig."
  echo "If the errors come from work that is not yours, leave it alone and tell the user."
  echo
  printf '%s\n' "${errors:-$output}" | head -n 20
} >&2
exit 2
