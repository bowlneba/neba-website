using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxReturnGuardConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Theory(DisplayName = "The database should allow one live return per bowler and per SSN for a form and year")]
    [InlineData(true, TestDisplayName = "Same bowler")]
    [InlineData(false, TestDisplayName = "Same SSN, another bowler")]
    public async Task UniqueIndex_ShouldRefuseASecondLiveReturn(bool sameBowler)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.BowlersAsync(
            fixture, [("Ann", "Archer", "523456781", 2_500m), ("Ben", "Baker", "523456782", 2_500m)], ct);
        var prepare = TaxFilingFactory.Create(returnCount: 2);
        var draft = TaxReturnDraftInputFactory.Create();
        await TaxFilingSeed.SaveAsync(fixture, [prepare], [TaxReturnFactory.CreatePrepared(prepare, bowlers[0].Id, draft)], ct);

        await using var db = fixture.CreateDbContext();
        var otherFiling = TaxFilingFactory.Create();
        var second = sameBowler
            ? TaxReturnFactory.Create(otherFiling, bowlers[0].Id,
                TaxReturnDraftInputFactory.Create(ssnHash: BowlerTaxProfileFactory.OtherSsnHash))
            : TaxReturnFactory.Create(otherFiling, bowlers[1].Id, draft);
        db.TaxFilings.Add(otherFiling);
        db.TaxReturns.Add(second);

        // Act
        var save = () => db.SaveChangesAsync(ct);

        // Assert
        await save.ShouldThrowAsync<UniqueConstraintException>();
    }

    [Fact(DisplayName = "A second writer of the same return should fail on the row version")]
    public async Task RowVersion_ShouldRefuseAStaleWrite()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlers = await TaxFilingSeed.OneBowlerAsync(fixture, ct);
        await TaxFilingSeed.DraftsAsync(fixture, bowlers, ct);
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        var mine = await first.TaxReturns.SingleAsync(ct);
        var theirs = await second.TaxReturns.SingleAsync(ct);
        var file = TaxFilingFactory.Create(kind: TaxFilingKind.File);
        var discard = TaxFilingFactory.Create(kind: TaxFilingKind.Discard);
        first.TaxFilings.Add(file);
        mine.StampForFiling(file);
        second.TaxFilings.Add(discard);
        theirs.Discard(discard, TaxFilingSeed.Now);
        await first.SaveChangesAsync(ct);

        // Act
        var save = () => second.SaveChangesAsync(ct);

        // Assert
        await save.ShouldThrowAsync<DbUpdateConcurrencyException>();
    }
}
