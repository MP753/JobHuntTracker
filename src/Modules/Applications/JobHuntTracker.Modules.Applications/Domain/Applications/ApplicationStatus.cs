namespace JobHuntTracker.Modules.Applications.Domain.Applications;

public enum ApplicationStatus
{
    /// <summary>The application was sent. Every application starts here.</summary>
    Applied,

    /// <summary>Interviews are in progress.</summary>
    Interviewing,

    /// <summary>The company made an offer.</summary>
    Offered,

    /// <summary>The company turned the candidate down.</summary>
    Rejected,

    /// <summary>The candidate turned the offer down.</summary>
    Declined,

    /// <summary>The candidate pulled out before an offer.</summary>
    Withdrawn,

    /// <summary>The company never replied.</summary>
    NoResponse,
}
