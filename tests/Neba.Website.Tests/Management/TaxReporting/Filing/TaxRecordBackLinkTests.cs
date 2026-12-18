using Bunit;

using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.Website.Tests.Management.TaxReporting.TinMatching;

namespace Neba.Website.Tests.Management.TaxReporting.Filing;

[UnitTest]
[Component("Website.Management.TaxFiling")]
public sealed class TaxRecordBackLinkTests : IDisposable
{
    private readonly BowlerTaxRecordHost _host = new();

    public void Dispose() => _host.Dispose();

    [Theory(DisplayName = "The tax record's back link should return where it was opened from")]
    [InlineData("?from=filing&year=2025", "/management/tax/filing?year=2025", "Back to 1099 Filing", TestDisplayName = "Filing")]
    [InlineData("?from=filing&year=2025&form=1099-nec", "/management/tax/filing?year=2025&form=1099-nec", "Back to 1099 Filing", TestDisplayName = "Filing, NEC")]
    [InlineData("?from=filing", "/management/tax/filing", "Back to 1099 Filing", TestDisplayName = "Filing, no year")]
    [InlineData("", "/management/tax/earnings", "Back to Earnings", TestDisplayName = "Earnings")]
    [InlineData("?from=elsewhere", "/management/tax/earnings", "Back to Earnings", TestDisplayName = "Unknown origin")]
    public async Task BackLink_ShouldFollowOrigin(string query, string href, string text)
    {
        // Arrange
        _host.SetupProfiles(BowlerTaxRecordHost.Profile(TinStatusValues.Verified));
        _host.Ctx.Services.GetRequiredService<NavigationManager>()
            .NavigateTo("/management/tax/earnings/tax-record/" + BowlerTaxRecordHost.BowlerId + query);

        // Act
        var cut = _host.Render();

        // Assert
        await cut.WaitForAssertionAsync(() => cut.Find(".tax-back a").TextContent.ShouldBe(text));
        cut.Find(".tax-back a").GetAttribute("href").ShouldBe(href);
    }
}