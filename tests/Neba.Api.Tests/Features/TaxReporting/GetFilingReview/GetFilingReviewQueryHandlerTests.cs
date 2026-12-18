using Neba.Api.Database;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetFilingReview;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetFilingReview;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetFilingReviewQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private async Task<FilingReviewDto> ReadAsync(CancellationToken ct, TaxForm? form = null)
    {
        await using AppDbContext db = fixture.CreateDbContext();
        var filer = TaxFilingSeed.Filer().Object;
        var handler = new GetFilingReviewQueryHandler(
            db, TaxFilingSeed.Reader(db, filer), TaxFilingSeed.Readiness(db), filer,
            TaxFilingSeed.Clock());

        return await handler.HandleAsync(new GetFilingReviewQuery(form ?? TaxForm.Misc1099, TaxFilingSeed.Year), ct);
    }

    [Fact(DisplayName = "A ready year should list its candidates, highest amount first, with no filing")]
    public async Task HandleAsync_ShouldListCandidates()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await TaxFilingSeed.BowlersAsync(
            fixture, [("Ann", "Archer", "523456781", 2_500m), ("Bea", "Baker", "523456782", 3_000m)], ct);

        // Act
        var review = await ReadAsync(ct);

        // Assert
        review.IsReady.ShouldBeTrue();
        review.IsPrepareOpen.ShouldBeTrue();
        review.Candidates.Select(c => c.BowlerName).ShouldBe(["Baker, Bea", "Archer, Ann"]);
        review.Blocked.ShouldBeEmpty();
        review.Returns.ShouldBeEmpty();
        review.LatestFiling.ShouldBeNull();
    }

    [Fact(DisplayName = "The 1099-NEC review should list the pay alone, ready once pay is marked complete")]
    public async Task HandleAsync_ShouldListPayForNec()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.PayAsync(fixture, bowlers[0].Id, 2_100m, ct);

        // Act
        var review = await ReadAsync(ct, TaxForm.Nec1099);

        // Assert
        review.IsReady.ShouldBeTrue();
        var candidate = review.Candidates.ShouldHaveSingleItem();
        candidate.Pay.ShouldBe(2_100m);
        candidate.TotalAmount.ShouldBe(2_100m);
        candidate.TournamentPrizeMoney.ShouldBe(0m);
    }

    [Fact(DisplayName = "A draft should be listed as a return, not a candidate, and be discardable and current")]
    public async Task HandleAsync_ShouldListDraft()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct);

        // Act
        var review = await ReadAsync(ct);

        // Assert
        review.Candidates.ShouldBeEmpty();
        var row = review.Returns.ShouldHaveSingleItem();
        row.Status.ShouldBe(TaxReturnStatus.Prepared.Name);
        row.CanDiscard.ShouldBeTrue();
        row.IsOutOfDate.ShouldBeFalse();
        row.CurrentTotalAmount.ShouldBeNull();
        review.LatestFiling.ShouldNotBeNull().Kind.ShouldBe(TaxFilingKind.Prepare.Name);
    }

    [Fact(DisplayName = "A draft whose amount no longer matches should show the current amounts and why")]
    public async Task HandleAsync_ShouldFlagChangedAmount()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        await TaxFilingSeed.SaveAsync(
            fixture, [prepare], [TaxReturnFactory.CreatePrepared(
                prepare, bowlers[0].Id,
                TaxReturnDraftInputFactory.Create(amounts: ReturnAmountsFactory.Create(9_999m)))], ct);

        // Act
        var review = await ReadAsync(ct);

        // Assert (the factory draft differs from the bowler's record in name, address and hash too)
        var stale = review.Returns.ShouldHaveSingleItem();
        stale.IsOutOfDate.ShouldBeTrue();
        stale.OutOfDateReasons.ShouldContain(StaleDraftReason.Amount.Name);
        stale.CurrentTotalAmount.ShouldBe(2_500m);
    }
}