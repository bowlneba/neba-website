using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

using static Neba.TestFactory.TaxReporting.BowlerTaxProfileFactory;

namespace Neba.Api.Tests.Database.Configurations;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class BowlerTaxProfileConfigurationTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>
{
    private async Task<BowlerId> SeedBowlerAsync()
    {
        await using var context = fixture.CreateDbContext();
        var bowler = BowlerFactory.Create();
        context.Bowlers.Add(bowler);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler.Id;
    }

    private async Task<BowlerId> SeedProfileAsync(BowlerTaxProfile? profile = null)
    {
        var bowlerId = profile?.BowlerId ?? await SeedBowlerAsync();

        await using var context = fixture.CreateDbContext();
        context.BowlerTaxProfiles.Add(profile ?? BowlerTaxProfileFactory.Create(bowlerId));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowlerId;
    }

    private static Task<BowlerTaxProfile> LoadAsync(AppDbContext context, BowlerId bowlerId)
        => context.BowlerTaxProfiles
            .Include(profile => profile.History)
            .Include(profile => profile.Differences)
            .SingleAsync(profile => profile.BowlerId == bowlerId, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "A profile should round trip with its history and differences")]
    public async Task SaveChanges_ShouldRoundTripProfileHistoryAndDifferences()
    {
        // Arrange
        await fixture.ResetAsync();
        var bowlerId = await SeedBowlerAsync();
        var profile = CreateManuallyVerified(bowlerId);
        profile.RecordDifference(OwnedField.LastName, ValidAt);

        // Act
        await SeedProfileAsync(profile);

        // Assert
        await using var context = fixture.CreateDbContext();
        var saved = await LoadAsync(context, bowlerId);
        saved.Status.ShouldBe(TinStatus.ManuallyVerified);
        saved.Owner.ShouldBe(NameOwner.Website);
        saved.PairHash.ShouldBe(ValidPairHash);
        saved.AttemptsUsed.ShouldBe((short)1);
        saved.LastAttemptAtUtc.ShouldBe(ValidAt);
        saved.VerifiedByName.ShouldBe(ValidActorName);
        saved.VerificationReason.ShouldBe(ValidReason);
        saved.Version.ShouldNotBe(0u);
        saved.History.ShouldHaveSingleItem().Action.ShouldBe(TaxProfileAction.ManuallyVerified);
        saved.Differences.ShouldHaveSingleItem().Field.ShouldBe(OwnedField.LastName);
    }

    [Fact(DisplayName = "A bowler should have only one profile")]
    public async Task SaveChanges_ShouldRefuseASecondProfile()
    {
        // Arrange
        await fixture.ResetAsync();
        var bowlerId = await SeedProfileAsync();

        // Act
        var exception = await Record.ExceptionAsync(() => SeedProfileAsync(BowlerTaxProfileFactory.Create(bowlerId)));

        // Assert
        exception.ShouldBeAssignableTo<DbUpdateException>();
    }

    [Fact(DisplayName = "A request id should be used by one profile only")]
    public async Task SaveChanges_ShouldRefuseADuplicateRequestId()
    {
        // Arrange
        await fixture.ResetAsync();
        await SeedProfileAsync(CreatePending(await SeedBowlerAsync()));
        var second = CreatePending(await SeedBowlerAsync());

        // Act
        var exception = await Record.ExceptionAsync(() => SeedProfileAsync(second));

        // Assert
        exception.ShouldBeAssignableTo<DbUpdateException>();
    }

    [Fact(DisplayName = "Many profiles should be allowed to have no request id")]
    public async Task SaveChanges_ShouldAllowManyNullRequestIds()
    {
        // Arrange
        await fixture.ResetAsync();
        await SeedProfileAsync();

        // Act
        await SeedProfileAsync();

        // Assert
        await using var context = fixture.CreateDbContext();
        (await context.BowlerTaxProfiles.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(2);
    }

    [Fact(DisplayName = "A second writer with a stale read should be refused")]
    public async Task SaveChanges_ShouldThrowConcurrencyException_WhenStale()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await fixture.ResetAsync();
        var bowlerId = await SeedProfileAsync();
        await using var first = fixture.CreateDbContext();
        await using var second = fixture.CreateDbContext();
        var firstRead = await LoadAsync(first, bowlerId);
        var secondRead = await LoadAsync(second, bowlerId);
        firstRead.BeginCheck(ValidFingerprint, Guid.NewGuid(), ValidAt);
        await first.SaveChangesAsync(ct);
        secondRead.BeginCheck(ValidFingerprint, Guid.NewGuid(), ValidAt);

        // Act
        var exception = await Record.ExceptionAsync(() => second.SaveChangesAsync(ct));

        // Assert
        exception.ShouldBeAssignableTo<DbUpdateConcurrencyException>();
    }

    [Fact(DisplayName = "Removing a difference should delete its row")]
    public async Task SaveChanges_ShouldDeleteARemovedDifference()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await fixture.ResetAsync();
        var profile = CreateWebsiteOwned(await SeedBowlerAsync());
        profile.RecordDifference(OwnedField.LastName, ValidAt);
        var bowlerId = await SeedProfileAsync(profile);
        await using var context = fixture.CreateDbContext();
        var saved = await LoadAsync(context, bowlerId);

        // Act
        saved.ClearDifference(OwnedField.LastName);
        await context.SaveChangesAsync(ct);

        // Assert
        context.ChangeTracker.Clear();
        (await LoadAsync(context, bowlerId)).Differences.ShouldBeEmpty();
    }
}
