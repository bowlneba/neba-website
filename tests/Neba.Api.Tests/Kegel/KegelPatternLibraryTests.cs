using System.Net;
using System.Text;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Options;

using Neba.Api.Kegel;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Kegel;

// Kegel's site is never called: the client is tested against a stub handler.
[UnitTest]
[Component("Kegel")]
public sealed class KegelPatternLibraryTests : IDisposable
{
    private static readonly Guid KegelId = new("fec2cae3-d052-ec11-8c62-000d3a5afd36");

    private readonly StubHttpMessageHandler _handler = new();
    private readonly FakeLogger<KegelPatternLibrary> _logger = new();
    private readonly List<HttpClient> _clients = [];

    public void Dispose()
    {
        _clients.ForEach(client => client.Dispose());
        _handler.Dispose();
    }

    private KegelPatternLibrary CreateLibrary(bool enabled = true, TimeSpan? timeout = null)
    {
        var client = new HttpClient(_handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://patternlibrary.kegel.net/")
        };

        if (timeout is { } limit)
        {
            client.Timeout = limit;
        }

        _clients.Add(client);

        return new KegelPatternLibrary(client, Options.Create(new KegelSettings { Enabled = enabled }), _logger);
    }

    private Task<KegelCheckResult> CheckAsync(string name = KegelPages.PatternName, KegelPatternLibrary? library = null)
        => (library ?? CreateLibrary()).CheckAsync(KegelId, name, TestContext.Current.CancellationToken);

    [Theory(DisplayName = "CheckAsync should match Kegel's name, ignoring case and extra spaces")]
    [InlineData("Dead Man's Curve V2", TestDisplayName = "same name")]
    [InlineData("  dead man's   CURVE v2 ", TestDisplayName = "other case and spacing")]
    public async Task CheckAsync_ShouldMatch_WhenNameIsTheSame(string name)
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, KegelPages.Pattern);

        // Act
        var result = await CheckAsync(name);

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.Matched);
        result.KegelName.ShouldBe(KegelPages.PatternName);
        _handler.Requests.ShouldHaveSingleItem().Uri.ShouldBe(
            new Uri("https://patternlibrary.kegel.net/pattern/fec2cae3-d052-ec11-8c62-000d3a5afd36"));
    }

    [Fact(DisplayName = "CheckAsync should report Kegel's name when it differs")]
    public async Task CheckAsync_ShouldReturnNameMismatch_WhenNameDiffers()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, KegelPages.Pattern);

        // Act
        var result = await CheckAsync("Viper");

        // Assert
        result.ShouldBe(new KegelCheckResult(KegelCheckOutcome.NameMismatch, KegelPages.PatternName));
    }

    [Theory(DisplayName = "CheckAsync should read a title that arrives in pieces")]
    [InlineData(1, TestDisplayName = "one byte a read")]
    [InlineData(5, TestDisplayName = "closing tag split")]
    public async Task CheckAsync_ShouldMatch_WhenTitleArrivesInPieces(int chunkSize)
    {
        // Arrange
        _handler.RespondWithBody(() => new ChunkedStream(Encoding.UTF8.GetBytes(KegelPages.Pattern), chunkSize));

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.Matched);
    }

    [Fact(DisplayName = "CheckAsync should report not found for a 404")]
    public async Task CheckAsync_ShouldReturnNotFound_WhenPageIsMissing()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.NotFound);

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotFound);
    }

    [Theory(DisplayName = "CheckAsync should report not found for a redirect to the 404 page")]
    [InlineData("/404", TestDisplayName = "relative")]
    [InlineData("https://patternlibrary.kegel.net/404", TestDisplayName = "absolute")]
    public async Task CheckAsync_ShouldReturnNotFound_WhenRedirectedTo404(string location)
    {
        // Arrange
        _handler.Redirect(location);

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotFound);
    }

    [Theory(DisplayName = "CheckAsync should not check when redirected anywhere else")]
    [InlineData("https://library.kegel.example/pattern/1", HttpStatusCode.MovedPermanently, TestDisplayName = "site moved")]
    [InlineData("/maintenance", HttpStatusCode.Redirect, TestDisplayName = "maintenance page")]
    public async Task CheckAsync_ShouldReturnNotChecked_WhenRedirectedElsewhere(string location, HttpStatusCode status)
    {
        // Arrange
        _handler.Redirect(location, status);

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotChecked);
    }

    [Theory(DisplayName = "CheckAsync should report not a pattern for a title that names none")]
    [InlineData("Kegel Pattern Library", TestDisplayName = "bare library title")]
    [InlineData(" | Kegel Pattern Library", TestDisplayName = "empty name")]
    public async Task CheckAsync_ShouldReturnNotAPattern_WhenTitleNamesNoPattern(string title)
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, KegelPages.Titled(title));

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotAPattern);
    }

    [Theory(DisplayName = "CheckAsync should not check against a page of another form")]
    [InlineData("<html><head><title>Down for maintenance</title></head></html>", TestDisplayName = "other title")]
    [InlineData("<html><body>No title</body></html>", TestDisplayName = "no title")]
    public async Task CheckAsync_ShouldReturnNotChecked_WhenPageHasAnotherForm(string page)
    {
        // Arrange
        _handler.Respond(HttpStatusCode.OK, page);

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotChecked);
    }

    [Fact(DisplayName = "CheckAsync should not check, and should log the status, when the site answers an error")]
    public async Task CheckAsync_ShouldReturnNotChecked_WhenStatusIsUnexpected()
    {
        // Arrange
        _handler.Respond(HttpStatusCode.ServiceUnavailable);

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotChecked);
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("503");
    }

    [Fact(DisplayName = "CheckAsync should not check, and should log the exception, when the site cannot be reached")]
    public async Task CheckAsync_ShouldReturnNotChecked_WhenRequestFails()
    {
        // Arrange
        _handler.Throw(new HttpRequestException("No route to host."));

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotChecked);
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Exception.ShouldBeOfType<HttpRequestException>();
    }

    [Fact(DisplayName = "CheckAsync should not check when the site does not answer in time")]
    public async Task CheckAsync_ShouldReturnNotChecked_WhenRequestTimesOut()
    {
        // Arrange
        _handler.Hang();

        // Act
        var result = await CheckAsync(library: CreateLibrary(timeout: TimeSpan.FromMilliseconds(100)));

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotChecked);
    }

    [Fact(DisplayName = "CheckAsync should call nothing when the check is turned off")]
    public async Task CheckAsync_ShouldReturnNotChecked_WhenDisabled()
    {
        // Arrange
        var library = CreateLibrary(enabled: false);

        // Act
        var result = await CheckAsync(library: library);

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotChecked);
        _handler.Requests.ShouldBeEmpty();
    }

    [Fact(DisplayName = "CheckAsync should let the caller's own cancellation through")]
    public async Task CheckAsync_ShouldThrow_WhenCallerCancels()
    {
        // Arrange
        _handler.Hang();
        using var caller = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
        var library = CreateLibrary();

        // Act
        Task act() => library.CheckAsync(KegelId, KegelPages.PatternName, caller.Token);

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(act);
    }

    [Theory(DisplayName = "CheckAsync should not check when the page body fails or never arrives")]
    [InlineData(true, TestDisplayName = "body read fails")]
    [InlineData(false, TestDisplayName = "body stalls")]
    public async Task CheckAsync_ShouldReturnNotChecked_WhenBodyCannotBeRead(bool fails)
    {
        // Arrange
        _handler.RespondWithBody(() => new BrokenStream(fails));

        // Act
        var result = await CheckAsync();

        // Assert
        result.Outcome.ShouldBe(KegelCheckOutcome.NotChecked);
        _handler.Requests.Count.ShouldBe(1);
    }

    private sealed class ChunkedStream(byte[] content, int chunkSize) : MemoryStream(content)
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => base.ReadAsync(buffer[..Math.Min(chunkSize, buffer.Length)], cancellationToken);

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }

    private sealed class BrokenStream(bool fails) : MemoryStream
    {
        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!fails)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            throw new IOException("The connection was reset.");
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();
    }
}