using System.Net;

using Azure.Core;

using Microsoft.Extensions.Options;

using Neba.Api.AzureMaps;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.AzureMaps;

[UnitTest]
[Component("AzureMaps")]
public sealed class AzureMapsAuthorizationHandlerTests
{
    [Fact(DisplayName = "The handler should add the account ID and a bearer token for the Maps scope")]
    public async Task SendAsync_ShouldAddClientIdAndBearerToken()
    {
        // Arrange
        TokenRequestContext requested = default;
        var credential = new Mock<TokenCredential>(MockBehavior.Strict);
        credential
            .Setup(c => c.GetTokenAsync(It.IsAny<TokenRequestContext>(), It.IsAny<CancellationToken>()))
            .Callback<TokenRequestContext, CancellationToken>((context, _) => requested = context)
            .ReturnsAsync(new AccessToken("the-token", DateTimeOffset.MaxValue));
        using var stub = new StubHttpMessageHandler();
        stub.Respond(HttpStatusCode.OK);
        using var handler = new AzureMapsAuthorizationHandler(
            credential.Object, Options.Create(new AzureMapsGeocodingSettings { AccountId = "maps-account-id" }))
        {
            InnerHandler = stub
        };
        using var client = new HttpClient(handler);

        // Act
        using var response = await client.GetAsync(new Uri("https://atlas.microsoft.com/"), TestContext.Current.CancellationToken);

        // Assert
        var headers = stub.Requests.ShouldHaveSingleItem().Headers;
        headers["x-ms-client-id"].ShouldBe("maps-account-id");
        headers["Authorization"].ShouldBe("Bearer the-token");
        requested.Scopes.ShouldBe(["https://atlas.microsoft.com/.default"]);
    }
}
