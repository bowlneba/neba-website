using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;

using Neba.Api.Compression;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Compression;

[IntegrationTest]
[Component("Compression")]
public sealed class ResponseCompressionConfigurationTests
{
    private static readonly string Body = new('a', 4096);

    [Theory(DisplayName = "An anonymous GET over HTTPS should be compressed with the format the caller accepts")]
    [InlineData("gzip, br, zstd", "zstd", TestDisplayName = "Zstandard preferred")]
    [InlineData("gzip, br", "br", TestDisplayName = "Brotli")]
    [InlineData("gzip", "gzip", TestDisplayName = "Gzip")]
    public async Task AnonymousGet_ShouldBeCompressed(string accepted, string expected)
    {
        // Arrange
        using var request = Request(HttpMethod.Get, accepted);

        // Act
        var encoding = await SendAsync(request);

        // Assert
        encoding.ShouldBe([expected]);
    }

    [Theory(DisplayName = "A request that carries credentials or changes something should not be compressed")]
    [InlineData("GET", "Authorization", "Bearer made-up-token", TestDisplayName = "Bearer token")]
    [InlineData("GET", "Cookie", ".Neba.Auth=made-up", TestDisplayName = "Cookie")]
    [InlineData("POST", null, null, TestDisplayName = "Anonymous POST, such as sign-in")]
    public async Task SensitiveRequest_ShouldNotBeCompressed(string method, string? header, string? value)
    {
        // Arrange
        using var request = Request(new HttpMethod(method), "gzip, br, zstd");
        if (header is not null)
        {
            request.Headers.Add(header, value);
        }

        // Act
        var encoding = await SendAsync(request);

        // Assert
        encoding.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A GET that signs in with a token in the query string should not be compressed")]
    public async Task QueryStringToken_ShouldNotBeCompressed_WhenPresent()
    {
        // Arrange
        using var request = Request(HttpMethod.Get, "gzip, br, zstd");
        request.RequestUri = new Uri("https://localhost/data?access_token=made-up-token");

        // Act
        var encoding = await SendAsync(request);

        // Assert
        encoding.ShouldBeEmpty();
    }

    private static HttpRequestMessage Request(HttpMethod method, string accepted)
    {
        var request = new HttpRequestMessage(method, new Uri("https://localhost/data"));
        request.Headers.TryAddWithoutValidation("Accept-Encoding", accepted);

        return request;
    }

    // The app is stopped, never disposed (docs/learnings/testing.md).
    private static async Task<List<string>> SendAsync(HttpRequestMessage request)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddPublicResponseCompression();

        var app = builder.Build();
        app.UsePublicResponseCompression();
        app.MapMethods("/data", ["GET", "POST"], () => Results.Text(Body, "application/json"));

        await app.StartAsync(TestContext.Current.CancellationToken);

        using var client = app.GetTestClient();
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        List<string> encoding = [.. response.Content.Headers.ContentEncoding];

        await app.StopAsync(TestContext.Current.CancellationToken);

        return encoding;
    }
}