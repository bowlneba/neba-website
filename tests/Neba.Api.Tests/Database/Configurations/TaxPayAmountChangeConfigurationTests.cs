using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxPayAmountChangeConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<BowlerId> SeedBowlerAsync(CancellationToken ct)
        => (await TaxPaySeed.SeedBowlersAsync(fixture, 1, ct))[0];

    [Fact(DisplayName = "Adds, changes and removals should read back without any pay amount row")]
    public async Task Save_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = await SeedBowlerAsync(ct);
        TaxPayAmountChange[] changes =
        [
            TaxPayAmountChangeFactory.Create(bowlerId: bowlerId, newAmount: 100m),
            TaxPayAmountChangeFactory.Create(bowlerId: bowlerId, oldAmount: 100m, newAmount: 100m),
            TaxPayAmountChangeFactory.Create(bowlerId: bowlerId, oldAmount: 100m, isRemoval: true),
        ];

        await using (var write = fixture.CreateDbContext())
        {
            write.TaxPayAmountChanges.AddRange(changes);
            await write.SaveChangesAsync(ct);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var saved = await db.TaxPayAmountChanges.ToListAsync(ct);

        // Assert
        saved.Select(change => (change.OldAmount, change.NewAmount))
            .ShouldBe([(null, 100m), (100m, 100m), (100m, null)], ignoreOrder: true);
    }

    [Fact(DisplayName = "A change for an unknown bowler should be refused")]
    public async Task Save_ShouldRefuseUnknownBowler()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();
        db.TaxPayAmountChanges.Add(TaxPayAmountChangeFactory.Create());

        // Act
        Task act() => db.SaveChangesAsync(ct);

        // Assert
        await Should.ThrowAsync<ReferenceConstraintException>(act);
    }
}
