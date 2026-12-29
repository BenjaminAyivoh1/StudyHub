namespace StudyHub.Api.Contracts;

/// <summary>
/// Sent by the site each time a page opens. Everything is optional; the server tidies it up.
/// ReferrerHost is only the website's name, such as "linkedin.com", never a full address.
/// </summary>
public record VisitRequest(string? Page, string? Source, string? ReferrerHost);

public record VisitCountResponse(string Name, int Visits);

/// <summary>Anonymous visit totals for admins. Shows where visitors came from, not who they are.</summary>
public record VisitStatsResponse(
    int Last7Days,
    int AllTime,
    IReadOnlyList<VisitCountResponse> BySource,
    IReadOnlyList<VisitCountResponse> ByPage);
