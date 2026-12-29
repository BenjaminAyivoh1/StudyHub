namespace StudyHub.Api.Domain;

/// <summary>
/// Anonymous visit counts: one row per day, page and source. Deliberately holds no IP address,
/// cookie, account or anything else that could identify a visitor.
/// </summary>
public class PageView
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateOnly Day { get; set; }

    /// <summary>The first part of the address, such as "notes" or "home".</summary>
    public string Page { get; set; } = string.Empty;

    /// <summary>Where the visit came from: a ?src= tag such as "linkedin", a website name, or "direct".</summary>
    public string Source { get; set; } = string.Empty;

    public int Visits { get; set; }
}
