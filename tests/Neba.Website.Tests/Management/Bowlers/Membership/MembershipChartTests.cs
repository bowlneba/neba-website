using ApexCharts;

using Bunit;

using Neba.Api.Contracts.Memberships.GetMemberCounts;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;
using Neba.Website.Server.Management.Bowlers.Membership;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipChartTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public MembershipChartTests()
    {
        _ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        _ctx.Services.AddApexCharts();
    }

    public void Dispose() => _ctx.Dispose();

    private static MemberMonthResponse Month(int year, int month, int? count, int? priorCount)
        => new()
        {
            MonthEnd = new DateOnly(year, month, 1).AddMonths(1).AddDays(-1),
            Count = count,
            PriorCount = priorCount
        };

    private IReadOnlyList<string[]> Rows(params MemberMonthResponse[] months)
    {
        var cut = _ctx.Render<MembershipChart>(p => p
            .Add(x => x.Year, 2026)
            .Add(x => x.Months, months)
            .Add(x => x.AsOf, new DateOnly(2026, 6, 15)));

        return [.. cut.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td").Select(cell => cell.TextContent.Trim()).ToArray())];
    }

    [Fact(DisplayName = "The table should show each month's counts")]
    public void Table_ShouldShowCounts()
    {
        // Arrange

        // Act
        var rows = Rows(MemberMonthResponseFactory.Create(monthEnd: new DateOnly(2026, 1, 31), count: 1240, priorCount: 612));

        // Assert
        rows.ShouldHaveSingleItem().ShouldBe(["January 2026", "1,240", "612"]);
    }

    [Fact(DisplayName = "The table should tell a month not started from a month with no data")]
    public void Table_ShouldTellNotYetFromNoData()
    {
        // Arrange

        // Act
        var rows = Rows(Month(2026, 5, 700, null), Month(2026, 7, null, 800));

        // Assert
        rows[0].ShouldBe(["May 2026", "700", "No data"]);
        rows[1].ShouldBe(["July 2026", "Not yet", "800"]);
    }
}
