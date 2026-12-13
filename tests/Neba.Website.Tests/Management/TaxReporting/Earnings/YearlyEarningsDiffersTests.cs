using System.Net;

using Bunit;

using Neba.Api.Contracts;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.TaxReporting.ListTinDifferences;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;
using Neba.Website.Server.Management.TaxReporting.Earnings;

namespace Neba.Website.Tests.Management.TaxReporting.Earnings;

[UnitTest]
[Component("Website.Management.TaxEarnings")]
public sealed class YearlyEarningsDiffersTests : IDisposable
{
    private const string Differs = "?year=2026&filter=differs";
    private const string Table = "section[aria-label='Differs from the Software']";

    private readonly TaxEarningsHost _host = new();

    public void Dispose() => _host.Dispose();

    private static string Text(IRenderedComponent<YearlyEarnings> cut)
        => cut.Find(Table).TextContent;

    [Fact(DisplayName = "Each row should link to the record and show the status and the fields that differ")]
    public async Task Differences_ShouldListBowlers()
    {
        // Arrange
        _host.SetupDifferences(TinDifferenceResponseFactory.Create(
            bowlerName: "Pat Sample",
            status: TinStatusValues.ManuallyVerified,
            fields: [OwnedFieldValues.LastName, OwnedFieldValues.Ssn]));

        // Act
        var cut = _host.Render(Differs);

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(Table + " tbody tr"));
        var link = cut.Find(Table + " tbody a");
        link.TextContent.ShouldBe("Pat Sample");
        link.GetAttribute("href").ShouldBe(TaxEarningsModule.TaxRecordHref(TinDifferenceResponseFactory.ValidBowlerId));
        cut.Find(Table + " .mgmt-pill").TextContent.ShouldBe("Manually verified");
        Text(cut).ShouldContain("Last name, SSN");
    }

    [Fact(DisplayName = "No differences should say so")]
    public async Task Differences_ShouldSayNone_WhenEmpty()
    {
        // Arrange & Act
        var cut = _host.Render(Differs);

        // Assert
        await cut.WaitForAssertionAsync(() => Text(cut).ShouldContain("No bowler differs from the Software."));
    }

    [Fact(DisplayName = "A failed load should offer Try again, which loads the rows")]
    public async Task Differences_ShouldOfferTryAgain_WhenLoadFails()
    {
        // Arrange
        _host.Api.SetupSequence(x => x.ListTinDifferencesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Failed<CollectionResponse<TinDifferenceResponse>>(HttpStatusCode.InternalServerError))
            .ReturnsAsync(_host.Responses.Ok(new CollectionResponse<TinDifferenceResponse>
            {
                Items = [TinDifferenceResponseFactory.Create()],
            }));
        var cut = _host.Render(Differs);
        await cut.WaitForAssertionAsync(() => Text(cut).ShouldContain("The differences could not be loaded."));

        // Act
        await cut.Find(Table + " button").ClickAsync(new());

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(Table + " tbody tr"));
    }

    [Theory(DisplayName = "The tab should carry the number of bowlers who differ")]
    [InlineData(0, "Differs from the Software (0)", TestDisplayName = "None")]
    [InlineData(3, "Differs from the Software (3)", TestDisplayName = "Some")]
    public async Task Tab_ShouldShowCount(int count, string expected)
    {
        // Arrange
        _host.Api.Setup(x => x.GetTaxProfileCountsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(TaxProfileCountsResponseFactory.Create(differsFromSoftwareCount: count)));

        // Act
        var cut = _host.Render(Differs);

        // Assert
        await cut.WaitForAssertionAsync(
            () => cut.Find(".tin-tabs a[aria-current=page]").TextContent.Trim().ShouldBe(expected));
    }

    [Fact(DisplayName = "The list should be read again each minute while a shown bowler is waiting")]
    public async Task Differences_ShouldReadAgain_WhilePending()
    {
        // Arrange
        _host.Api.SetupSequence(x => x.ListTinDifferencesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(_host.Responses.Ok(new CollectionResponse<TinDifferenceResponse>
            {
                Items = [TinDifferenceResponseFactory.Create(status: TinStatusValues.Pending)],
            }))
            .ReturnsAsync(_host.Responses.Ok(new CollectionResponse<TinDifferenceResponse>
            {
                Items = [TinDifferenceResponseFactory.Create(status: TinStatusValues.Verified)],
            }));
        var cut = _host.Render(Differs);
        await cut.WaitForAssertionAsync(() => cut.Find(Table + " .mgmt-pill").TextContent.ShouldBe("Pending"));

        // Act
        _host.Time.Advance(TimeSpan.FromSeconds(60));

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(Table + " .mgmt-pill").TextContent.ShouldBe("Verified"));
    }
}