using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Neba.Api.Discord;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.OrderRequiredMail;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.OrderRequiredMail;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class OrderRequiredMailJobHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset January25 = new(2027, 1, 25, 14, 0, 0, TimeSpan.Zero);

    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();
    private readonly Mock<IManualInterventionNotifier> _notifier = new(MockBehavior.Strict);
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly RecordingTaxFilingAuditLog _audit = new();
    private readonly List<DiscordAlert> _alerts = [];

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _notifier.Setup(n => n.NotifyAsync(It.IsAny<DiscordAlert>(), It.IsAny<CancellationToken>()))
            .Callback((DiscordAlert alert, CancellationToken _) => _alerts.Add(alert))
            .Returns(Task.CompletedTask);
    }

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<TaxReturnId> FiledAsync(CancellationToken ct)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var row = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id, delivery: DeliveryMethod.OnlineAccess);
        prepare.MarkAlerted(TaxFilingSeed.Now);
        file.MarkAlerted(TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        return row.Id;
    }

    private void Consent(FilerCallOutcome outcome, TaxReturnId id, ConsentStatus? consent = null)
        => _filer.Setup(f => f.GetConsentAsync(
                It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorConsent>(outcome,
                consent is null ? [] : [new(id, FilerReturnOutcome.Done, new VendorConsent(consent, null))]));

    private void Orders(TaxReturnId id, FilerReturnOutcome outcome)
        => _filer.Setup(f => f.OrderMailAsync(It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(FilerCallOutcome.Completed,
                [new(id, outcome, outcome == FilerReturnOutcome.Done ? new FilerDone() : null)]));

    private async Task RunAsync(CancellationToken ct, DateTimeOffset? now = null)
    {
        var clock = new FakeTimeProvider(now ?? January25);
        await using var db = fixture.CreateDbContext();
        await new OrderRequiredMailJobHandler(
                db, TaxFilingSeed.Lock(), new MailOrderer(db, _filer.Object, clock),
                new TaxFilingAlerts(db, TinTestLocks.Granting().Object, _notifier.Object, clock,
                    NullLogger<TaxFilingAlerts>.Instance),
                _audit, TinTestLocks.Granting().Object, _scheduler, clock)
            .ExecuteAsync(new OrderRequiredMailJob(), ct);
    }

    private async Task<TaxReturn> SavedAsync(CancellationToken ct)
        => (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();

    private void OrderedTimes(Times times)
        => _filer.Verify(
            f => f.OrderMailAsync(It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()), times);

    [Fact(DisplayName = "No mail should be ordered before January 25 Eastern")]
    public async Task ExecuteAsync_ShouldOrderNothing_BeforeThe25th()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await FiledAsync(ct);

        // Act
        await RunAsync(ct, new DateTimeOffset(2027, 1, 24, 14, 0, 0, TimeSpan.Zero));

        // Assert
        OrderedTimes(Times.Never());
        (await SavedAsync(ct)).MailRequestedAtUtc.ShouldBeNull();
    }

    [Fact(DisplayName = "Mail should be ordered, audited and counted in an alert for an online-only return with no consent")]
    public async Task ExecuteAsync_ShouldOrderAndReport()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await FiledAsync(ct);
        Consent(FilerCallOutcome.Completed, id);
        Orders(id, FilerReturnOutcome.Done);

        // Act
        await RunAsync(ct);

        // Assert
        (await SavedAsync(ct)).MailOrderedAtUtc.ShouldNotBeNull();
        var audited = _audit.AutomaticMail.ShouldHaveSingleItem();
        audited.TaxYear.ShouldBe(TaxFilingSeed.Year);
        audited.Count.ShouldBe(1);
        _alerts.ShouldHaveSingleItem();
        _scheduler.Scheduled.ShouldNotBeEmpty();
    }

    [Fact(DisplayName = "A failed consent read should not stop the mail order")]
    public async Task ExecuteAsync_ShouldOrder_WhenConsentReadFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await FiledAsync(ct);
        Consent(FilerCallOutcome.Unknown, id);
        Orders(id, FilerReturnOutcome.Done);

        // Act
        await RunAsync(ct);

        // Assert
        (await SavedAsync(ct)).MailOrderedAtUtc.ShouldNotBeNull();
    }

    [Fact(DisplayName = "A bowler found to have consented should get no mail")]
    public async Task ExecuteAsync_ShouldSkipConsented()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await FiledAsync(ct);
        Consent(FilerCallOutcome.Completed, id, ConsentStatus.Consented);

        // Act
        await RunAsync(ct);

        // Assert
        OrderedTimes(Times.Never());
        (await SavedAsync(ct)).ConsentStatus.ShouldBe(ConsentStatus.Consented);
    }

    [Fact(DisplayName = "A second run should order nothing")]
    public async Task ExecuteAsync_ShouldNotOrderTwice()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await FiledAsync(ct);
        Consent(FilerCallOutcome.Completed, id);
        Orders(id, FilerReturnOutcome.Done);
        await RunAsync(ct);

        // Act
        await RunAsync(ct);

        // Assert
        OrderedTimes(Times.Once());
    }

    [Fact(DisplayName = "A refused order should alert and be tried again")]
    public async Task ExecuteAsync_ShouldAlert_WhenRefused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await FiledAsync(ct);
        Consent(FilerCallOutcome.Completed, id);
        Orders(id, FilerReturnOutcome.Refused);

        // Act
        await RunAsync(ct);

        // Assert
        (await SavedAsync(ct)).MailRequestedAtUtc.ShouldBeNull();
        _audit.AutomaticMail.ShouldBeEmpty();
        _alerts.ShouldHaveSingleItem();
    }

    [Theory(DisplayName = "An order that never reached TaxBandits should not alert")]
    [InlineData("NotSent", TestDisplayName = "Not sent")]
    [InlineData("RateLimited", TestDisplayName = "Rate limited")]
    public async Task ExecuteAsync_ShouldNotAlert_WhenNothingWasSent(string outcome)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await FiledAsync(ct);
        Consent(FilerCallOutcome.Completed, id);
        _filer.Setup(f => f.OrderMailAsync(It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(Enum.Parse<FilerCallOutcome>(outcome), []));

        // Act
        await RunAsync(ct);

        // Assert
        (await SavedAsync(ct)).MailRequestedAtUtc.ShouldBeNull();
        _alerts.ShouldBeEmpty();
    }
}
