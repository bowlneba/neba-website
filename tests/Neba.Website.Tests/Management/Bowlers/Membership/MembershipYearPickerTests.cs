using Bunit;

using Neba.Api.Contracts.Memberships.ListMembershipYears;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Memberships;
using Neba.Website.Server.Management.Bowlers.Membership;

namespace Neba.Website.Tests.Management.Bowlers.Membership;

[UnitTest]
[Component("Memberships")]
public sealed class MembershipYearPickerTests : IDisposable
{
    private readonly BunitContext _ctx = new();

    public void Dispose() => _ctx.Dispose();

    private static IReadOnlyCollection<MembershipYearResponse> TwoYears()
        =>
        [
            MembershipYearResponseFactory.Create(year: 2026, isCurrent: true),
            MembershipYearResponseFactory.Create(year: 2025, isCurrent: false)
        ];

    [Fact(DisplayName = "Should mark the current year in its label")]
    public void Render_ShouldLabelCurrentYear()
    {
        // Arrange

        // Act
        var cut = _ctx.Render<MembershipYearPicker>(p => p
            .Add(x => x.Years, TwoYears())
            .Add(x => x.Selected, 2026));

        // Assert
        var options = cut.FindAll("option");
        options[0].TextContent.ShouldBe("2026 (current)");
        options[1].TextContent.ShouldBe("2025");
    }

    [Fact(DisplayName = "Should disable the picker while the years are not loaded")]
    public void Render_ShouldDisable_WhenYearsNull()
    {
        // Arrange

        // Act
        var cut = _ctx.Render<MembershipYearPicker>(p => p
            .Add(x => x.Years, null)
            .Add(x => x.Selected, 2026));

        // Assert
        cut.Find("select").HasAttribute("disabled").ShouldBeTrue();
        cut.FindAll("option").ShouldBeEmpty();
    }

    [Fact(DisplayName = "Choosing another year should report it")]
    public void Change_ShouldReportYear()
    {
        // Arrange
        int? reported = null;
        var cut = _ctx.Render<MembershipYearPicker>(p => p
            .Add(x => x.Years, TwoYears())
            .Add(x => x.Selected, 2026)
            .Add(x => x.OnChange, year => reported = year));

        // Act
        cut.Find("select").Change("2025");

        // Assert
        reported.ShouldBe(2025);
    }

    [Fact(DisplayName = "Choosing the selected year again should report nothing")]
    public void Change_ShouldNotReport_WhenSameYear()
    {
        // Arrange
        int? reported = null;
        var cut = _ctx.Render<MembershipYearPicker>(p => p
            .Add(x => x.Years, TwoYears())
            .Add(x => x.Selected, 2026)
            .Add(x => x.OnChange, year => reported = year));

        // Act
        cut.Find("select").Change("2026");

        // Assert
        reported.ShouldBeNull();
    }

    [Fact(DisplayName = "A value that is not a year should report nothing")]
    public void Change_ShouldNotReport_WhenNotNumeric()
    {
        // Arrange
        int? reported = null;
        var cut = _ctx.Render<MembershipYearPicker>(p => p
            .Add(x => x.Years, TwoYears())
            .Add(x => x.Selected, 2026)
            .Add(x => x.OnChange, year => reported = year));

        // Act
        cut.Find("select").Change("abc");

        // Assert
        reported.ShouldBeNull();
    }

    [Fact(DisplayName = "Choosing a year with no callback should not throw")]
    public void Change_ShouldNotThrow_WhenNoCallback()
    {
        // Arrange
        var cut = _ctx.Render<MembershipYearPicker>(p => p
            .Add(x => x.Years, TwoYears())
            .Add(x => x.Selected, 2026));

        // Act
        var act = () => cut.Find("select").Change("2025");

        // Assert
        Should.NotThrow(act);
    }
}
