using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.BackgroundJobs;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.CheckTin;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.CheckTin;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class CheckTinCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<(Neba.Api.Features.TaxReporting.CheckTin.CheckTinCommandHandler Handler, Mock<IBackgroundJobScheduler> Scheduler,
        Neba.Api.Database.AppDbContext Db, BowlerId Bowler)> ArrangeAsync(TinSubmitResult reply, bool withSsn = true)
    {
        var bowler = BowlerFactory.Create();
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Bowlers.Add(bowler);

            if (withSsn)
            {
                seed.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id));
            }

            await seed.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var db = fixture.CreateDbContext();
        var matcher = new Mock<ITinMatcher>(MockBehavior.Strict);
        matcher.Setup(m => m.SubmitAsync(It.IsAny<Guid>(), It.IsAny<Name>(), It.IsAny<Encrypted<BowlerPii>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(reply);
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler.Setup(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>())).Returns("job-id");
        scheduler.Setup(s => s.AddOrUpdateRecurring(
            "tin-refresh-pending", It.IsAny<RefreshPendingTinChecksJob>(), "0 */4 * * *"));
        var hasher = TestBowlerPii.CreateHasher();
        var reader = new TinSsnReader(db);
        var submitter = new TinCheckSubmitter(
            db, new TinProfiles(db, reader, hasher, TinTestLocks.Granting().Object), reader, matcher.Object, hasher,
            scheduler.Object, new FakeTimeProvider(BowlerTaxProfileFactory.ValidAt), NullLogger<TinCheckSubmitter>.Instance);

        return (new CheckTinCommandHandler(submitter, scheduler.Object), scheduler, db, bowler.Id);
    }

    [Theory(DisplayName = "An outcome that checked nothing should be an error")]
    [InlineData("NoCredit", "TaxReporting.TinProfile.NoCredit", TestDisplayName = "No credit")]
    [InlineData("RateLimited", "TaxReporting.TinProfile.RateLimited", TestDisplayName = "Rate limited")]
    [InlineData("NotSent", "TaxReporting.TinProfile.ServiceUnavailable", TestDisplayName = "Not sent")]
    [InlineData("Rejected", "TaxReporting.TinProfile.SubmissionRejected", TestDisplayName = "Rejected")]
    public async Task HandleAsync_ShouldReturnError(string outcome, string code)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (handler, scheduler, db, bowler) = await ArrangeAsync(
            TinSubmitResultFactory.Create(Enum.Parse<TinSubmitOutcome>(outcome)));
        await using var owned = db;

        // Act
        var result = await handler.HandleAsync(new CheckTinCommand { BowlerId = bowler }, ct);

        // Assert
        result.FirstError.Code.ShouldBe(code);
        scheduler.Verify(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()), Times.Never);
    }

    [Theory(DisplayName = "A waiting check should be returned as Pending with follow-ups scheduled")]
    [InlineData("Accepted", TestDisplayName = "Accepted")]
    [InlineData("Unknown", TestDisplayName = "No reply")]
    public async Task HandleAsync_ShouldScheduleFollowUps_WhenPending(string outcome)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (handler, scheduler, db, bowler) = await ArrangeAsync(
            TinSubmitResultFactory.Create(Enum.Parse<TinSubmitOutcome>(outcome)));
        await using var owned = db;

        // Act
        var result = await handler.HandleAsync(new CheckTinCommand { BowlerId = bowler }, ct);

        // Assert
        result.Value.Status.ShouldBe("pending");
        result.Value.TriesLeft.ShouldBe(2);
        scheduler.Verify(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()), Times.Exactly(5));
    }

    [Fact(DisplayName = "A settled check should schedule nothing")]
    public async Task HandleAsync_ShouldScheduleNothing_WhenSettled()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (handler, scheduler, db, bowler) = await ArrangeAsync(
            TinSubmitResultFactory.Create(answer: TinAnswer.Matched));
        await using var owned = db;

        // Act
        var result = await handler.HandleAsync(new CheckTinCommand { BowlerId = bowler }, ct);

        // Assert
        result.Value.Status.ShouldBe("verified");
        scheduler.Verify(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()), Times.Never);
    }

    [Fact(DisplayName = "A check that cannot start should pass its error on")]
    public async Task HandleAsync_ShouldPassError_WhenNoSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var (handler, _, db, bowler) = await ArrangeAsync(TinSubmitResultFactory.Create(), withSsn: false);
        await using var owned = db;

        // Act
        var result = await handler.HandleAsync(new CheckTinCommand { BowlerId = bowler }, ct);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.NoSsn);
    }
}
