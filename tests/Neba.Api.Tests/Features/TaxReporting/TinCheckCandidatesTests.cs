using Microsoft.Extensions.Time.Testing;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TinCheckCandidatesTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static ITaxFormAmountSource Source(params IEnumerable<TaxFormAmount> amounts)
    {
        var source = new Mock<ITaxFormAmountSource>(MockBehavior.Strict);
        source.SetupGet(s => s.Form).Returns(TaxForm.Misc1099);
        source.Setup(s => s.ListReportableAsync(2026, It.IsAny<CancellationToken>())).ReturnsAsync([.. amounts]);

        return source.Object;
    }

    private static TaxFormAmount Amount(BowlerId id, decimal amount = 2_000m, bool hasSsn = true)
        => TaxFormAmountFactory.Create(id, amount: amount, hasSsnOnFile: hasSsn);

    [Fact(DisplayName = "Candidates should be bowlers with an SSN who are unchecked, or Unverified with a try left")]
    public async Task ListAsync_ShouldSelectUnverifiedWithSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        List<BowlerId> ids = [.. Enumerable.Range(1, 5).Select(_ => BowlerId.New())];
        var (unchecked_, noSsn, unverified, failed, pending) = (ids[0], ids[1], ids[2], ids[3], ids[4]);

        await using var db = fixture.CreateDbContext();
        db.Bowlers.AddRange(ids.Select((id, index) => BowlerFactory.Create(id: id, websiteId: index + 1, legacyId: index + 1)));
        db.BowlerTaxProfiles.AddRange(
            BowlerTaxProfileFactory.Create(unverified),
            BowlerTaxProfileFactory.CreateFailed(
                failed, new("failed-pair", "failed-ssn")),
            BowlerTaxProfileFactory.CreatePending(
                pending, new("pending-pair", "pending-ssn"), Guid.CreateVersion7()));
        await db.SaveChangesAsync(ct);

        var candidates = new TinCheckCandidates(
            [Source(Amount(unchecked_), Amount(noSsn, hasSsn: false), Amount(unverified), Amount(failed), Amount(pending))],
            db,
            new FakeTimeProvider(BowlerTaxProfileFactory.ValidAt));

        // Act
        var result = await candidates.ListAsync(2026, ct);

        // Assert
        result.ShouldBe([.. new[] { unchecked_, unverified }.OrderBy(id => id.Value)]);
    }

    [Fact(DisplayName = "Amounts from two sources should be added for one bowler")]
    public async Task ReadReportableAsync_ShouldSumSources()
    {
        // Arrange
        var id = BowlerId.New();
        ITaxFormAmountSource[] sources = [Source(Amount(id, 2_000m)), Source(Amount(id, 600m))];

        // Act
        var amounts = await sources.ReadReportableAsync(TaxForm.Misc1099, 2026, TestContext.Current.CancellationToken);

        // Assert
        amounts.ShouldHaveSingleItem().Value.Amount.ShouldBe(2_600m);
    }
}