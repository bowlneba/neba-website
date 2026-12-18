using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.MarkTaxReturnCorrected;
using Neba.Api.Tests.Security.TwoFactor;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Security;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.MarkTaxReturnCorrected;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class MarkTaxReturnCorrectedCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly RecordingTaxFilingAuditLog _audit = new();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private static readonly Ulid StaffId = Ulid.NewUlid();

    private MarkTaxReturnCorrectedCommandHandler Handler(AppDbContext db)
        => new(
            db, TaxFilingSeed.Lock(),
            new FilingActorReader(new StubStoredSessionReader
            {
                Record = StoredRefreshTokenFactory.Create(
                    authenticationMethods: AuthenticationMethods.TwoFactor,
                    twoFactorCodeAcceptedAt: TaxFilingSeed.Now)
            }),
            TaxFilingSeed.Sources(db), _audit, TaxFilingSeed.Clock());

    private async Task<TaxReturnId> SeedAsync(CancellationToken ct, Action<TaxReturn>? change = null, bool sent = true)
    {
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var row = sent
            ? TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id)
            : TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id);
        change?.Invoke(row);
        await TaxFilingSeed.SaveAsync(fixture, sent ? [prepare, file] : [prepare], [row], ct);

        return row.Id;
    }

    private async Task<ErrorOr.ErrorOr<ErrorOr.Updated>> RunAsync(TaxReturnId id, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await Handler(db).HandleAsync(new MarkTaxReturnCorrectedCommand(id, new FilingCaller(StaffId, "staff@example.com")), ct);
    }

    private static void Flag(TaxReturn row) => row.CheckEarnings(row.Amounts.Total + 1m, TaxFilingSeed.Now);

    [Fact(DisplayName = "Marking a flagged return should record the current total and audit it")]
    public async Task HandleAsync_ShouldMarkAndAudit()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedAsync(ct, Flag);

        // Act
        var result = await RunAsync(id, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var saved = (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single();
        saved.NeedsCorrection.ShouldBeFalse();
        saved.CorrectedTotal.ShouldBe(2_500m);
        saved.CorrectedBy.ShouldBe(StaffId.ToString());
        _audit.Corrected.ShouldBe([id]);
    }

    [Fact(DisplayName = "Marking twice should succeed and audit once")]
    public async Task HandleAsync_ShouldSucceed_WhenRepeated()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedAsync(ct, Flag);
        await RunAsync(id, ct);

        // Act
        var result = await RunAsync(id, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        _audit.Corrected.Count.ShouldBe(1);
    }

    [Theory(DisplayName = "A return that is not flagged or not sent should be refused")]
    [InlineData(true, "TaxReporting.TaxReturn.NotFlagged", TestDisplayName = "Not flagged")]
    [InlineData(false, "TaxReporting.TaxReturn.NotSent", TestDisplayName = "Not sent")]
    public async Task HandleAsync_ShouldRefuse(bool sent, string code)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedAsync(ct, sent: sent);

        // Act
        var result = await RunAsync(id, ct);

        // Assert
        result.FirstError.Code.ShouldBe(code);
        _audit.Corrected.ShouldBeEmpty();
    }

    [Fact(DisplayName = "An unknown return should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;

        // Act
        var result = await RunAsync(TaxReturnId.New(), ct);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorOr.ErrorType.NotFound);
    }

    [Fact(DisplayName = "Marking a flagged 1099-NEC return should record the pay only, not the prize money")]
    public async Task HandleAsync_ShouldRecordPayOnly_ForNec()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted(form: TaxForm.Nec1099);
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File, form: TaxForm.Nec1099);
        var row = TaxReturnFactory.CreateFiled(
            file, prepare, bowlers[0].Id,
            TaxReturnDraftInputFactory.Create(amounts: ReturnAmountsFactory.Create(0m, pay: 2_500m)));
        row.CheckEarnings(3_000m, TaxFilingSeed.Now);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [row], ct);

        await using (var db = fixture.CreateDbContext())
        {
            db.TaxPayAmounts.Add(TaxPayAmountFactory.Create(bowlerId: bowlers[0].Id, amount: 3_100m));
            await db.SaveChangesAsync(ct);
        }

        // Act
        var result = await RunAsync(row.Id, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        (await TaxFilingSeed.ReturnsAsync(fixture, ct)).Single().CorrectedTotal.ShouldBe(3_100m);
    }
}