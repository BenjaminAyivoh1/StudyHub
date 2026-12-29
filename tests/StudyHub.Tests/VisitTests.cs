using Microsoft.EntityFrameworkCore;
using StudyHub.Api.Contracts;
using StudyHub.Api.Domain;
using StudyHub.Api.Services;

namespace StudyHub.Tests;

public class VisitTests
{
    private static readonly DateOnly Today = new(2026, 12, 29);
    private static readonly DateTime Now = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    // ----- where a visit came from -----

    [Fact]
    public void A_source_tag_wins_over_the_referring_website()
    {
        Assert.Equal("linkedin", VisitService.SourceFor("LinkedIn", "www.google.com"));
    }

    [Fact]
    public void Without_a_tag_the_referring_website_is_used_without_www()
    {
        Assert.Equal("linkedin.com", VisitService.SourceFor(null, "www.linkedin.com"));
    }

    [Fact]
    public void Without_a_tag_or_referrer_the_visit_is_direct()
    {
        Assert.Equal("direct", VisitService.SourceFor("", ""));
        Assert.Equal("direct", VisitService.SourceFor(null, null));
    }

    [Fact]
    public void Tags_with_odd_characters_are_ignored()
    {
        Assert.Equal("direct", VisitService.SourceFor("<script>", null));
        Assert.Equal("direct", VisitService.SourceFor("a b c", null));
    }

    [Fact]
    public void Referrer_hosts_that_are_not_plain_names_are_ignored()
    {
        Assert.Equal("direct", VisitService.SourceFor(null, "https://evil.example/path?x=1"));
    }

    // ----- which page -----

    [Fact]
    public void Unknown_pages_are_counted_as_other()
    {
        Assert.Equal("note", VisitService.NormalizePage("NOTE"));
        Assert.Equal("home", VisitService.NormalizePage(null));
        Assert.Equal("other", VisitService.NormalizePage("/secret/path"));
    }

    // ----- recording -----

    [Fact]
    public async Task Repeat_visits_add_to_one_daily_row()
    {
        await using var db = TestDb.Create();
        var service = new VisitService(db);

        await service.RecordAsync(new VisitRequest("note", "linkedin", null), Today);
        await service.RecordAsync(new VisitRequest("note", "linkedin", null), Today);
        await service.RecordAsync(new VisitRequest("note", "whatsapp", null), Today);

        var rows = await db.PageViews.OrderBy(p => p.Source).ToListAsync();
        Assert.Equal(2, rows.Count);
        Assert.Equal(("linkedin", 2), (rows[0].Source, rows[0].Visits));
        Assert.Equal(("whatsapp", 1), (rows[1].Source, rows[1].Visits));
    }

    [Fact]
    public void A_page_view_holds_only_counts_not_anything_about_the_visitor()
    {
        var names = typeof(PageView).GetProperties().Select(p => p.Name).ToArray();
        Assert.DoesNotContain(names, n => n.Contains("Ip", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(names, n => n.Contains("User", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(names, n => n.Contains("Cookie", StringComparison.OrdinalIgnoreCase));
    }

    // ----- admin totals -----

    [Fact]
    public async Task Stats_count_the_last_7_days_separately_from_all_time()
    {
        await using var db = TestDb.Create();
        db.PageViews.AddRange(
            new PageView { Day = Today, Page = "home", Source = "linkedin", Visits = 5 },
            new PageView { Day = Today.AddDays(-6), Page = "note", Source = "whatsapp", Visits = 3 },
            new PageView { Day = Today.AddDays(-7), Page = "note", Source = "direct", Visits = 10 });
        await db.SaveChangesAsync();

        var stats = await new AdminService(db).GetVisitStatsAsync(Now);

        Assert.Equal(8, stats.Last7Days);
        Assert.Equal(18, stats.AllTime);
    }

    [Fact]
    public async Task Stats_list_sources_and_pages_biggest_first()
    {
        await using var db = TestDb.Create();
        db.PageViews.AddRange(
            new PageView { Day = Today, Page = "home", Source = "direct", Visits = 2 },
            new PageView { Day = Today, Page = "note", Source = "linkedin", Visits = 7 },
            new PageView { Day = Today, Page = "note", Source = "whatsapp", Visits = 4 });
        await db.SaveChangesAsync();

        var stats = await new AdminService(db).GetVisitStatsAsync(Now);

        Assert.Equal(new[] { "linkedin", "whatsapp", "direct" }, stats.BySource.Select(s => s.Name));
        Assert.Equal(new[] { "note", "home" }, stats.ByPage.Select(p => p.Name));
        Assert.Equal(11, stats.ByPage[0].Visits);
    }

    [Fact]
    public async Task Stats_are_zero_when_nobody_has_visited()
    {
        await using var db = TestDb.Create();

        var stats = await new AdminService(db).GetVisitStatsAsync(Now);

        Assert.Equal(0, stats.Last7Days);
        Assert.Equal(0, stats.AllTime);
        Assert.Empty(stats.BySource);
    }
}

