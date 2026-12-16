using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.TaxBandits;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxBanditsHostsTests
{
    [Theory(DisplayName = "Each environment should have its own fixed hosts")]
    [InlineData("Sandbox", "https://testoauth.expressauth.net/v2/tbsauth", "https://testapi.taxbandits.com/v1.7.3/", "https://testapi.taxbandits.com/v2.0.0/", TestDisplayName = "Sandbox")]
    [InlineData("live", "https://oauth.expressauth.net/v2/tbsauth", "https://api.taxbandits.com/v1.7.3/", "https://api.taxbandits.com/v2.0.0/", TestDisplayName = "Live, any case")]
    public void For_ShouldReturnTheHosts(string environment, string token, string api, string filingApi)
    {
        // Arrange & Act
        var hosts = TaxBanditsHosts.For(environment);

        // Assert
        hosts.ShouldNotBeNull();
        hosts.Token.ShouldBe(new Uri(token));
        hosts.Api.ShouldBe(new Uri(api));
        hosts.FilingApi.ShouldBe(new Uri(filingApi));
    }
}