using System.Net;

using Bunit;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;

using static Neba.Website.Tests.Management.TaxReporting.Pay.TaxPayHost;

namespace Neba.Website.Tests.Management.TaxReporting.Pay;

[UnitTest]
[Component("Website.Management.TaxPay")]
public sealed class TaxPayEntryCountTests : IDisposable
{
    private readonly TaxPayHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact(DisplayName = "Each tournament should show its name, type, source and entries")]
    public void Panel_ShouldListTournaments()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(Count(
            Line("Spring Open", 40), Line("Baker Open", 36, type: TournamentType.Baker))));

        // Act
        var cut = _host.Render();

        // Assert
        var rows = CountTable(cut).QuerySelectorAll("tbody tr");
        rows[0].TextContent.ShouldContain("Spring Open");
        rows[0].TextContent.ShouldContain("Squad scores");
        rows[0].TextContent.ShouldContain("40");
        rows[1].TextContent.ShouldContain("Baker, Software check-ins (paid)");
        CountTable(cut).QuerySelector("tfoot")!.TextContent.ShouldContain("76");
    }

    [Fact(DisplayName = "A tournament with no count should show a dash")]
    public void Panel_ShouldShowDash_WhenEntriesAreNull()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(Count(
            Line("Baker Classic", null, gap: TaxPayCountGapValues.CountMissing, type: TournamentType.Baker))));

        // Act
        var cut = _host.Render();

        // Assert
        CountTable(cut).QuerySelectorAll("tbody td")[^1].TextContent.Trim().ShouldBe("-");
    }

    [Fact(DisplayName = "A count that is not final should name each gap tournament with its reason")]
    public void Panel_ShouldShowNotice_WhenCountIsNotFinal()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(NotFinal()));

        // Act
        var cut = _host.Render();

        // Assert
        var notice = cut.Find(".pc-notice").TextContent;
        notice.ShouldContain("Count not final.");
        notice.ShouldContain("Fall Singles (not finished yet)");
        notice.ShouldContain("Baker Classic (entry count missing)");
    }

    [Fact(DisplayName = "A final count should show no notice")]
    public void Panel_ShouldShowNoNotice_WhenCountIsFinal()
    {
        // Arrange

        // Act
        var cut = _host.Render();

        // Assert
        cut.FindAll(".pc-notice").ShouldBeEmpty();
    }

    [Fact(DisplayName = "The list should keep three columns, with no phone table layout")]
    public void Panel_ShouldKeepThreeColumns()
    {
        // Arrange

        // Act
        var cut = _host.Render();

        // Assert
        CountTable(cut).QuerySelectorAll("thead th").Select(th => th.TextContent.Trim())
            .ShouldBe(["Ended", "Tournament", "Entries"]);
        CountTable(cut).ClassList.ShouldNotContain("neba-data-table");
    }

    [Fact(DisplayName = "A year with no tournaments should say so")]
    public void Panel_ShouldSayNoTournaments_WhenNoneEnded()
    {
        // Arrange
        _host.SetupCount(Year, _host.Ok(Count()));

        // Act
        var cut = _host.Render();

        // Assert
        Text(cut).ShouldContain("No tournaments ended in 2026.");
    }

    [Fact(DisplayName = "A failed count should keep the old list on screen after a reload")]
    public async Task Reload_ShouldKeepLines_WhenTheSecondLoadFails()
    {
        // Arrange
        _host.SetupPay(Year, _host.Responses.Failed<Neba.Api.Contracts.TaxReporting.GetTaxPay.TaxPayResponse>(HttpStatusCode.InternalServerError));
        _host.SetupCount(
            Year,
            _host.Ok(Count(Line("Spring Open", 40))),
            _host.Responses.Failed<TaxPayEntryCountResponse>(HttpStatusCode.InternalServerError));
        var cut = _host.Render();

        // Act
        await ClickAsync(cut, "Reload");

        // Assert
        CountTable(cut).QuerySelector("tbody")!.TextContent.ShouldContain("Spring Open");
        Text(cut).ShouldContain("The entry count could not be reloaded and may be old.");
    }
}
