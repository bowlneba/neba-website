using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxBandits;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsTokenProviderTests
{
    [Fact(DisplayName = "The token request should carry a signed JWT and the reference id")]
    public async Task GetAsync_ShouldSendSignedJwtAndReferer()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token();
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var token = await harness.Tokens.GetAsync(ct);

        // Assert
        token.Value.ShouldBe(TaxBanditsReplies.AccessToken);
        var request = server.Requests.ShouldHaveSingleItem();
        request.Headers!["Referer"][0].ShouldBe(TaxBanditsSettingsFactory.ValidReferenceId);
        var parts = request.Headers["Authentication"][0].Split('.');
        parts.Length.ShouldBe(3);
        Decode(parts[0])["alg"]!.ToString().ShouldBe("HS256");
        var claims = Decode(parts[1]);
        claims["iss"]!.ToString().ShouldBe(TaxBanditsSettingsFactory.ValidClientId);
        claims["sub"]!.ToString().ShouldBe(TaxBanditsSettingsFactory.ValidClientId);
        claims["aud"]!.ToString().ShouldBe(TaxBanditsSettingsFactory.ValidUserToken);
        ((long)claims["iat"]!).ShouldBe(TaxBanditsHarness.Now.ToUnixTimeSeconds());
        var signature = HMACSHA256.HashData(
            Encoding.UTF8.GetBytes(TaxBanditsSettingsFactory.ValidClientSecret),
            Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}"));
        parts[2].ShouldBe(Base64Url.EncodeToString(signature));
    }

    [Theory(DisplayName = "A token should be kept until five minutes before it expires")]
    [InlineData(3299, 1, TestDisplayName = "Still fresh")]
    [InlineData(3300, 2, TestDisplayName = "Five minutes left")]
    public async Task GetAsync_ShouldRenewEarly(int secondsLater, int requests)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token();
        await using var harness = new TaxBanditsHarness(server);
        await harness.Tokens.GetAsync(ct);
        harness.Clock.Advance(TimeSpan.FromSeconds(secondsLater));

        // Act
        await harness.Tokens.GetAsync(ct);

        // Assert
        server.Requests.Count.ShouldBe(requests);
    }

    [Fact(DisplayName = "A dropped token should be asked for again")]
    public async Task Drop_ShouldForceANewToken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token();
        await using var harness = new TaxBanditsHarness(server);
        await harness.Tokens.GetAsync(ct);

        // Act
        harness.Tokens.Drop();
        await harness.Tokens.GetAsync(ct);

        // Assert
        server.Requests.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "Callers at the same moment should share one token request")]
    public async Task GetAsync_ShouldSendOneRequest_WhenConcurrent()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token();
        await using var harness = new TaxBanditsHarness(server);

        // Act
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => harness.Tokens.GetAsync(ct)));

        // Assert
        server.Requests.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A refused token request should give our own error")]
    public async Task GetAsync_ShouldReturnRefused_WhenRefused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token(401, TaxBanditsReplies.WrongReferenceToken);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var token = await harness.Tokens.GetAsync(ct);

        // Assert
        token.FirstError.Code.ShouldBe("TaxBandits.Token.Refused");
        token.FirstError.Description.ShouldNotContain("Referer");
    }

    [Theory(DisplayName = "A token reply that cannot be used should give our own error")]
    [InlineData("{}", "TaxBandits.Token.Unreadable", TestDisplayName = "No token in it")]
    [InlineData("not json", "TaxBandits.Token.Unreachable", TestDisplayName = "Not JSON")]
    public async Task GetAsync_ShouldReturnOurError_WhenReplyUnusable(string body, string code)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token(200, body);
        await using var harness = new TaxBanditsHarness(server);

        // Act
        var token = await harness.Tokens.GetAsync(ct);

        // Assert
        token.FirstError.Code.ShouldBe(code);
    }

    private static JsonNode Decode(string part) => JsonNode.Parse(Base64Url.DecodeFromChars(part))!;
}
