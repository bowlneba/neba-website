using Hangfire;

using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.BackgroundJobs;
using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxBanditsConnectionCheckJobTests
{
    [Fact(DisplayName = "The check should ask for a new token even when one is held")]
    public async Task ExecuteAsync_ShouldRequestANewToken()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token();
        await using var harness = new TaxBanditsHarness(server);
        await harness.Tokens.GetAsync(ct);
        var handler = new TaxBanditsConnectionCheckJobHandler(harness.Tokens);

        // Act
        await handler.ExecuteAsync(new TaxBanditsConnectionCheckJob(), ct);

        // Assert
        server.Requests.Count.ShouldBe(2);
    }

    [Fact(DisplayName = "A refused check should throw our own code and no vendor text")]
    public async Task ExecuteAsync_ShouldThrow_WhenRefused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        using var server = new TaxBanditsServer().Token(401, TaxBanditsReplies.WrongReferenceToken);
        await using var harness = new TaxBanditsHarness(server);
        var handler = new TaxBanditsConnectionCheckJobHandler(harness.Tokens);

        // Act
        var exception = await Should.ThrowAsync<InvalidOperationException>(
            () => handler.ExecuteAsync(new TaxBanditsConnectionCheckJob(), ct));

        // Assert
        exception.Message.ShouldBe("TaxBandits connection check failed: TaxBandits.Token.Refused.");
    }

    [Fact(DisplayName = "The check should be listed for staff and queued once a minute after start")]
    public void UseTaxBanditsConnectionCheckJob_ShouldRegisterAndEnqueueOnce()
    {
        // Arrange
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler
            .Setup(s => s.AddOrUpdateRecurring(
                "taxbandits-connection-check", It.IsAny<TaxBanditsConnectionCheckJob>(), Cron.Never()))
            .Verifiable();
        scheduler
            .Setup(s => s.EnqueueOnce(
                It.IsAny<TaxBanditsConnectionCheckJob>(), "taxbandits-connection-check", TimeSpan.FromMinutes(1)))
            .Verifiable();
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton(scheduler.Object);
        var app = builder.Build();

        // Act
        app.UseTaxBanditsConnectionCheckJob();

        // Assert
        scheduler.VerifyAll();
    }
}
