using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.OrderMailedCopy;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.OrderMailedCopy;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class OrderMailedCopyCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly RecordingBackgroundJobScheduler _scheduler = new();
    private readonly RecordingTaxFilingAuditLog _audit = new();
    private readonly Mock<IInformationReturnFiler> _filer = TaxFilingSeed.Filer();
    private readonly StubStoredSessionReader _sessions = new()
    {
        Record = StoredRefreshTokenFactory.Create(twoFactorCodeAcceptedAt: TaxFilingSeed.Now),
    };

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private OrderMailedCopyCommandHandler Handler(AppDbContext db)
        => new(db, TaxFilingSeed.Lock(), new FilingActorReader(_sessions),
            new MailOrderer(db, _filer.Object, TaxFilingSeed.Clock()), _filer.Object,
            _audit, _scheduler, TaxFilingSeed.Clock());

    private static OrderMailedCopyCommand Command(TaxReturnId id)
        => new(id, new FilingCaller(Ulid.NewUlid(), "staff@example.com"));

    private async Task<TaxReturn> FiledAsync(CancellationToken ct, Action<TaxReturn>? change = null)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var row = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id, delivery: DeliveryMethod.OnlineAccess);
        change?.Invoke(row);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        return row;
    }

    private void ReadsConsent(TaxReturnId id, ConsentStatus consent)
        => _filer.Setup(f => f.GetConsentAsync(
                It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorConsent>(FilerCallOutcome.Completed,
                [new(id, FilerReturnOutcome.Done, new VendorConsent(consent, null))]));

    private void Orders(FilerCallOutcome outcome, TaxReturnId id)
        => _filer.Setup(f => f.OrderMailAsync(It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<FilerDone>(outcome,
                outcome == FilerCallOutcome.Completed ? [new(id, FilerReturnOutcome.Done, new FilerDone())] : []));

    private async Task<TaxReturn> SavedAsync(CancellationToken ct)
        => (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();

    [Fact(DisplayName = "An unknown return should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = TaxReturnId.New();
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(id), ct);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.NotFound(id));
    }

    [Fact(DisplayName = "An order should be saved and audited")]
    public async Task HandleAsync_ShouldOrderAndAudit()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await FiledAsync(ct);
        ReadsConsent(row.Id, ConsentStatus.NotYetConsented);
        Orders(FilerCallOutcome.Completed, row.Id);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(row.Id), ct);

        // Assert
        result.Value.AlreadyOrdered.ShouldBeFalse();
        (await SavedAsync(ct)).MailOrderedAtUtc.ShouldNotBeNull();
        _audit.Filings.ShouldHaveSingleItem().Kind.ShouldBe(TaxFilingKind.Mail);
    }

    [Fact(DisplayName = "A second order should send nothing")]
    public async Task HandleAsync_ShouldNotOrderTwice()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await FiledAsync(ct);
        ReadsConsent(row.Id, ConsentStatus.NotYetConsented);
        Orders(FilerCallOutcome.Completed, row.Id);
        await using (var first = fixture.CreateDbContext())
        {
            await Handler(first).HandleAsync(Command(row.Id), ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(row.Id), ct);

        // Assert
        result.Value.AlreadyOrdered.ShouldBeTrue();
        _filer.Verify(
            f => f.OrderMailAsync(It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact(DisplayName = "A bowler who has consented since should not be mailed")]
    public async Task HandleAsync_ShouldRefuse_WhenConsentedSince()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await FiledAsync(ct);
        ReadsConsent(row.Id, ConsentStatus.Consented);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(row.Id), ct);

        // Assert (OrderMailAsync has no setup, so a call throws)
        result.FirstError.ShouldBe(TaxReturnErrors.Consented);
        (await SavedAsync(ct)).ConsentStatus.ShouldBe(ConsentStatus.Consented);
    }

    [Fact(DisplayName = "An order with no answer less than a day ago should not be sent again")]
    public async Task HandleAsync_ShouldNotReorder_WhenUnclearToday()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await FiledAsync(ct, filed => filed.RequestMail(null, TaxFilingSeed.Now.AddHours(-1)));
        _filer.Setup(f => f.GetStatusAsync(
                It.IsAny<string>(), It.IsAny<IReadOnlyList<VendorReturn>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FilerReply<VendorReturnStatus>(FilerCallOutcome.Unknown, []));
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(row.Id), ct);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.MailResultUnknown);
    }

    [Fact(DisplayName = "A lost reply should keep the marker and say the result is unknown")]
    public async Task HandleAsync_ShouldKeepMarker_WhenReplyIsLost()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var row = await FiledAsync(ct);
        ReadsConsent(row.Id, ConsentStatus.NotYetConsented);
        Orders(FilerCallOutcome.Unknown, row.Id);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await Handler(db).HandleAsync(Command(row.Id), ct);

        // Assert
        result.FirstError.ShouldBe(TaxReturnErrors.MailResultUnknown);
        var saved = await SavedAsync(ct);
        saved.MailRequestedAtUtc.ShouldNotBeNull();
        saved.MailOrderedAtUtc.ShouldBeNull();
    }
}
