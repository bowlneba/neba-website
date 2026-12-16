using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TinCheckSubmitterTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly Mock<ITinMatcher> _matcher = new(MockBehavior.Strict);
    private readonly Mock<IBackgroundJobScheduler> _scheduler = new(MockBehavior.Strict);
    private readonly FakeLogger<TinCheckSubmitter> _logger = new();

    public async ValueTask InitializeAsync()
    {
        // The submitter watches before each send; a match or a failure schedules nothing else.
        _scheduler.Setup(s => s.AddOrUpdateRecurring(
            "tin-refresh-pending", It.IsAny<RefreshPendingTinChecksJob>(), "0 */4 * * *"));
        await fixture.ResetAsync();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Bowler> SeedAsync(bool withSsn = true, Func<BowlerId, BowlerTaxProfile>? profile = null)
    {
        var bowler = BowlerFactory.Create();
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);

        if (withSsn)
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id));
        }

        if (profile is not null)
        {
            db.BowlerTaxProfiles.Add(profile(bowler.Id));
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    private async Task<BowlerTaxProfile> ReadProfileAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.BowlerTaxProfiles.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
    }

    private TinCheckSubmitter CreateSubmitter(
        AppDbContext db, IKeyedLockProvider? locks = null, TimeProvider? clock = null)
    {
        var hasher = TestBowlerPii.CreateHasher();
        var reader = new TinSsnReader(db);

        return new TinCheckSubmitter(
            db,
            new TinProfiles(db, reader, hasher, locks ?? TinTestLocks.Granting().Object),
            reader,
            _matcher.Object,
            hasher,
            _scheduler.Object,
            clock ?? new FakeTimeProvider(BowlerTaxProfileFactory.ValidAt),
            _logger);
    }

    private void Reply(TinSubmitResult result, Func<Task>? during = null)
        => _matcher
            .Setup(m => m.SubmitAsync(It.IsAny<Guid>(), It.IsAny<Name>(), It.IsAny<Encrypted<BowlerPii>>(),
                It.Is<CancellationToken>(token => !token.CanBeCanceled)))
            .Returns(async () =>
            {
                if (during is not null)
                {
                    await during();
                }

                return result;
            });

    [Fact(DisplayName = "The check should be saved as Pending before TaxBandits is called")]
    public async Task SubmitAsync_ShouldSavePendingFirst()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync();
        BowlerTaxProfile? seen = null;
        Reply(TinSubmitResultFactory.Create(TinSubmitOutcome.Unknown), async () => seen = await ReadProfileAsync());
        await using var db = fixture.CreateDbContext();

        // Act
        await CreateSubmitter(db).SubmitAsync(bowler.Id, ct);

        // Assert
        seen.ShouldNotBeNull();
        seen.Status.ShouldBe(TinStatus.Pending);
        seen.RequestId.ShouldNotBeNull();
        seen.AttemptsUsed.ShouldBe((short)1);
    }

    [Theory(DisplayName = "Each outcome should leave the matching status, error code and tries")]
    [InlineData("Rejected", "Unverified", "SubmissionRejected", 3, TestDisplayName = "Rejected")]
    [InlineData("NoCredit", "Unverified", "NoCredit", 3, TestDisplayName = "No credit")]
    [InlineData("RateLimited", "Unverified", "RateLimited", 3, TestDisplayName = "Rate limited")]
    [InlineData("NotSent", "Unverified", "ServiceUnavailable", 3, TestDisplayName = "Not sent")]
    [InlineData("NotPrepared", "Unverified", "ServiceUnavailable", 3, TestDisplayName = "Not prepared")]
    [InlineData("NameNotSendable", "Failed", "NameNotSendable", 3, TestDisplayName = "Name not sendable")]
    [InlineData("NoTriesLeft", "Failed", "SubmissionRejected", 0, TestDisplayName = "SSN locked by TaxBandits")]
    [InlineData("Unknown", "Pending", null, 2, TestDisplayName = "Unknown")]
    [InlineData("Accepted", "Pending", null, 2, TestDisplayName = "Accepted")]
    public async Task SubmitAsync_ShouldStoreOutcome(string outcome, string status, string? code, int triesLeft)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync();
        Reply(TinSubmitResultFactory.Create(Enum.Parse<TinSubmitOutcome>(outcome)));
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateSubmitter(db).SubmitAsync(bowler.Id, ct);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Outcome.ToString().ShouldBe(outcome);
        result.Value.TriesLeft.ShouldBe(triesLeft);
        var profile = await ReadProfileAsync();
        profile.Status.ToString().ShouldBe(status, StringCompareShould.IgnoreCase);
        profile.LastErrorCode.ShouldBe(code);
    }

    [Fact(DisplayName = "A match should verify the pair, move the bowler's row version and cap the tries")]
    public async Task SubmitAsync_ShouldVerify_WhenMatched()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync();
        await using var reading = fixture.CreateDbContext();
        var before = (await reading.Bowlers.AsNoTracking().SingleAsync(ct)).Version;
        Reply(TinSubmitResultFactory.Create(answer: TinAnswer.Matched, triesLeft: 1));
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateSubmitter(db).SubmitAsync(bowler.Id, ct);

        // Assert
        result.Value.Status.ShouldBe(TinStatus.Verified);
        result.Value.TriesLeft.ShouldBe(2);
        (await ReadProfileAsync()).Owner.ShouldBe(NameOwner.Website);
        (await reading.Bowlers.AsNoTracking().SingleAsync(ct)).Version.ShouldNotBe(before);
    }

    [Fact(DisplayName = "A caller that cancels during the send should still have the reply stored")]
    public async Task SubmitAsync_ShouldStoreReply_WhenCallerCancels()
    {
        // Arrange
        var bowler = await SeedAsync();
        using var caller = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        Reply(TinSubmitResultFactory.Create(answer: TinAnswer.NotMatched), caller.CancelAsync);
        await using var db = fixture.CreateDbContext();

        // Act
        await CreateSubmitter(db).SubmitAsync(bowler.Id, caller.Token);

        // Assert
        (await ReadProfileAsync()).Status.ShouldBe(TinStatus.Failed);
    }

    [Fact(DisplayName = "A matcher that throws should leave the check Pending, and a second one is refused")]
    public async Task SubmitAsync_ShouldStayPending_WhenMatcherThrows()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync();
        _matcher
            .Setup(m => m.SubmitAsync(It.IsAny<Guid>(), It.IsAny<Name>(), It.IsAny<Encrypted<BowlerPii>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("made-up"));
        await using var db = fixture.CreateDbContext();
        var submitter = CreateSubmitter(db);

        // Act
        var exception = await Record.ExceptionAsync(() => submitter.SubmitAsync(bowler.Id, ct));
        var second = await submitter.SubmitAsync(bowler.Id, ct);

        // Assert
        exception.ShouldBeOfType<HttpRequestException>();
        second.FirstError.ShouldBe(TinProfileErrors.CheckPending);
        _matcher.Invocations.ShouldHaveSingleItem();
    }

    private static BowlerTaxProfile Verified(BowlerId id)
        => BowlerTaxProfileFactory.CreateWebsiteOwned(
            id,
            TinPairHash.Compute(
                TestBowlerPii.CreateHasher(), BowlerFactory.Create().Name, TestBowlerPii.Hash(SsnFactory.ValidSsn)));

    [Theory(DisplayName = "A check that cannot start should not call TaxBandits")]
    [InlineData("busy", "TaxReporting.TinProfile.Busy", TestDisplayName = "Lock refused")]
    [InlineData("noBowler", "TaxReporting.Bowler.NotFound", TestDisplayName = "No such bowler")]
    [InlineData("noSsn", "TaxReporting.TinProfile.NoSsn", TestDisplayName = "No SSN")]
    [InlineData("verified", "TaxReporting.TinProfile.AlreadyVerified", TestDisplayName = "Already verified")]
    public async Task SubmitAsync_ShouldNotSend_WhenRefused(string refusal, string code)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync(
            withSsn: refusal != "noSsn",
            profile: refusal == "verified" ? Verified : null);
        var locks = TinTestLocks.Granting();

        if (refusal == "busy")
        {
            locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IDisposable?)null);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateSubmitter(db, locks.Object)
            .SubmitAsync(refusal == "noBowler" ? BowlerId.New() : bowler.Id, ct);

        // Assert
        result.FirstError.Code.ShouldBe(code);
        _matcher.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A name changed during the send should not be verified")]
    public async Task SubmitAsync_ShouldNotVerify_WhenNameChangedDuringSend()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync();
        Reply(TinSubmitResultFactory.Create(answer: TinAnswer.Matched), async () =>
        {
            await using var other = fixture.CreateDbContext();
            (await other.Bowlers.SingleAsync(ct)).ChangeName(NameFactory.Create("Jane", "Doe"));
            await other.SaveChangesAsync(ct);
        });
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateSubmitter(db).SubmitAsync(bowler.Id, ct);

        // Assert
        result.Value.Status.ShouldBe(TinStatus.Unverified);
        (await ReadProfileAsync()).Owner.ShouldBe(NameOwner.Software);
    }

    [Fact(DisplayName = "A lock reported for an SSN replaced during the send should not use up the new one's tries")]
    public async Task SubmitAsync_ShouldKeepNewSsnTries_WhenResetDuringSend()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync();
        Reply(TinSubmitResultFactory.Create(TinSubmitOutcome.NoTriesLeft), async () =>
        {
            await using var other = fixture.CreateDbContext();
            (await other.BowlerTaxProfiles.SingleAsync(ct)).ResetIfPairChanged(BowlerTaxProfileFactory.NewSsnFingerprint);
            await other.SaveChangesAsync(ct);
        });
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateSubmitter(db).SubmitAsync(bowler.Id, ct);

        // Assert
        result.Value.TriesLeft.ShouldBe(3);
        (await ReadProfileAsync()).Status.ShouldBe(TinStatus.Unverified);
    }

    [Fact(DisplayName = "A save conflict on the reply should report Unknown from the stored row and log it")]
    public async Task SubmitAsync_ShouldReportStoredRow_WhenReplySaveConflicts()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedAsync();
        Reply(TinSubmitResultFactory.Create(TinSubmitOutcome.Rejected));
        await using var db = fixture.CreateDbContext();

        // The clock is read after the reply's load, so the second read can change the row under it.
        var clock = new CallbackClock(secondRead: () =>
        {
            using var other = fixture.CreateDbContext();
            other.BowlerTaxProfiles.ExecuteUpdate(set => set.SetProperty(p => p.AttemptsUsed, (short)3));
        });

        // Act
        var result = await CreateSubmitter(db, clock: clock).SubmitAsync(bowler.Id, ct);

        // Assert
        result.Value.Outcome.ShouldBe(TinSubmitOutcome.Unknown);
        result.Value.Status.ShouldBe(TinStatus.Pending);
        result.Value.TriesLeft.ShouldBe(0);
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    private sealed class CallbackClock(Action secondRead) : TimeProvider
    {
        private int _reads;

        public override DateTimeOffset GetUtcNow()
        {
            if (++_reads == 2)
            {
                secondRead();
            }

            return BowlerTaxProfileFactory.ValidAt;
        }
    }
}