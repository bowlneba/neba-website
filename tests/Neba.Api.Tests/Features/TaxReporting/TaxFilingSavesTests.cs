using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxFilingSavesTests(AppDbContextFixture fixture) : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "A save over another person's change should be a conflict")]
    public async Task SaveOrConflictAsync_ShouldReturnConcurrentChange()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        var prepare = TaxFilingFactory.CreateCompleted();
        var file = TaxFilingFactory.CreateCompleted(TaxFilingKind.File);
        var seeded = TaxReturnFactory.CreateFiled(file, prepare, bowlers[0].Id);
        await TaxFilingSeed.SaveAsync(fixture, [prepare, file], [seeded], ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        var mine = (await first.FindTaxReturnAsync(seeded.Id, ct))!;
        var theirs = (await second.FindTaxReturnAsync(seeded.Id, ct))!;
        theirs.CheckEarnings(theirs.Amounts.Total + 1m, TaxFilingSeed.Now);
        await second.SaveOrConflictAsync(ct);
        mine.CheckEarnings(mine.Amounts.Total + 2m, TaxFilingSeed.Now);

        // Act
        var result = await first.SaveOrConflictAsync(ct);

        // Assert
        result.FirstError.ShouldBe(TaxFilingRequestErrors.ConcurrentChange);
    }
}
