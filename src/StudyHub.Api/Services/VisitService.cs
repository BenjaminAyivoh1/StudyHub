using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StudyHub.Api.Contracts;
using StudyHub.Api.Data;
using StudyHub.Api.Domain;

namespace StudyHub.Api.Services;

/// <summary>Counts anonymous page views. Keeps only daily totals, never who the visitor is.</summary>
public interface IVisitService
{
    Task RecordAsync(VisitRequest request, DateOnly today, CancellationToken ct = default);
}

public class VisitService(AppDbContext db) : IVisitService
{
    private static readonly HashSet<string> KnownPages = new()
    {
        "home", "note", "new", "edit", "login", "signup", "admin", "quizzes", "quiz", "host", "join", "history", "practice",
    };

    private static readonly Regex SourceTag = new("^[a-z0-9-]{1,30}$", RegexOptions.Compiled);
    private static readonly Regex HostName = new("^[a-z0-9.-]{1,60}$", RegexOptions.Compiled);

    public async Task RecordAsync(VisitRequest request, DateOnly today, CancellationToken ct = default)
    {
        var page = NormalizePage(request.Page);
        var source = SourceFor(request.Source, request.ReferrerHost);

        var row = await db.PageViews.FirstOrDefaultAsync(p => p.Day == today && p.Page == page && p.Source == source, ct);
        if (row is null)
        {
            db.PageViews.Add(new PageView { Day = today, Page = page, Source = source, Visits = 1 });
        }
        else
        {
            row.Visits++;
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Two visits created the same row at the same moment. Losing one count is fine for a rough tally.
        }
    }

    /// <summary>Known page names only, so the stats can't be filled with made-up addresses.</summary>
    public static string NormalizePage(string? page)
    {
        var name = (page ?? "home").Trim().ToLowerInvariant();
        return KnownPages.Contains(name) ? name : "other";
    }

    /// <summary>
    /// A ?src= tag wins, then the website the visitor came from, then "direct".
    /// Only the website name is kept (for example "linkedin.com"), never the full address.
    /// </summary>
    public static string SourceFor(string? src, string? referrerHost)
    {
        var tag = (src ?? "").Trim().ToLowerInvariant();
        if (SourceTag.IsMatch(tag)) return tag;

        var host = (referrerHost ?? "").Trim().ToLowerInvariant();
        if (host.StartsWith("www.")) host = host[4..];
        if (HostName.IsMatch(host)) return host;

        return "direct";
    }
}
