using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TinProfilesTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static TinProfiles Profiles(AppDbContext db)
        => new(db, new TinSsnReader(db), TestBowlerPii.CreateHasher(), TinTestLocks.Granting().Object);

    private async Task<Bowler> SeedBowlerAsync(bool withSsn = true, int? legacyId = null)
    {
        var bowler = BowlerFactory.Create(id: BowlerId.New(), legacyId: legacyId);
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);

        if (withSsn)
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id));
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    private async Task SeedProfileAsync(BowlerTaxProfile profile)
    {
        await using var db = fixture.CreateDbContext();
        db.BowlerTaxProfiles.Add(profile);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static TinFingerprint FingerprintOf(Name name, string digits = SsnFactory.ValidSsn)
        => TinPairHash.Compute(TestBowlerPii.CreateHasher(), name, TestBowlerPii.Hash(digits));

    [Theory(DisplayName = "The lock should be keyed by bowler and wait ten seconds unless told otherwise")]
    [InlineData(false, 10, TestDisplayName = "Request wait")]
    [InlineData(true, 60, TestDisplayName = "Job wait")]
    public async Task LockAsync_ShouldKeyByBowler(bool forJob, int seconds)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = BowlerId.New();
        var locks = TinTestLocks.Granting();
        await using var db = fixture.CreateDbContext();
        var profiles = new TinProfiles(db, new TinSsnReader(db), TestBowlerPii.CreateHasher(), locks.Object);

        // Act
        using var held = forJob
            ? await profiles.LockAsync(bowlerId, TinProfiles.JobLockWait, ct)
            : await profiles.LockAsync(bowlerId, ct);

        // Assert
        held.ShouldNotBeNull();
        locks.Verify(l => l.TryAcquireAsync($"tin-profile:{bowlerId}", TimeSpan.FromSeconds(seconds), ct));
    }

    [Fact(DisplayName = "The reader should give the hash and ciphertext of the stored SSN, and print neither")]
    public async Task ReadForSendAsync_ShouldReturnTheStoredValue()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync();
        await using var db = fixture.CreateDbContext();
        var stored = await db.Set<BowlerSsn>().AsNoTracking().SingleAsync(ssn => ssn.BowlerId == bowler.Id, ct);

        // Act
        var ssn = await new TinSsnReader(db).ReadForSendAsync(bowler.Id, ct);

        // Assert
        ssn.ShouldNotBeNull();
        ssn.Encrypted.ShouldBe(stored.Ssn.ToEncrypted());
        ssn.Hash.ShouldBe(TestBowlerPii.Hash(SsnFactory.ValidSsn));
        ssn.ToString().ShouldBe("[REDACTED]");
    }

    [Fact(DisplayName = "The reader should give nothing for a bowler with no SSN")]
    public async Task Reader_ShouldReturnNothing_WhenNoSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync(withSsn: false);
        await using var db = fixture.CreateDbContext();
        var reader = new TinSsnReader(db);

        // Act
        var ssn = await reader.ReadForSendAsync(bowler.Id, ct);
        var hashes = await reader.ReadHashesAsync([bowler.Id], ct);

        // Assert
        ssn.ShouldBeNull();
        hashes.ShouldBeEmpty();
    }

    [Fact(DisplayName = "The fingerprint should be read from the stored name and SSN")]
    public async Task ReadFingerprintAsync_ShouldHashTheStoredPair()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync();
        var withoutSsn = await SeedBowlerAsync(withSsn: false);
        await using var db = fixture.CreateDbContext();
        var profiles = Profiles(db);

        // Act
        var found = await profiles.ReadFingerprintAsync(bowler.Id, ct);
        var noSsn = await profiles.ReadFingerprintAsync(withoutSsn.Id, ct);
        var noBowler = await profiles.ReadFingerprintAsync(BowlerId.New(), ct);

        // Assert
        found.ShouldBe(FingerprintOf(bowler.Name));
        noSsn.ShouldBeNull();
        noBowler.ShouldBeNull();
    }

    [Theory(DisplayName = "A profile should reset only when its name has changed")]
    [InlineData(false, TestDisplayName = "Same pair")]
    [InlineData(true, TestDisplayName = "New name")]
    public async Task ResetIfChangedAsync_ShouldReset_WhenNameChanged(bool renamed)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync();
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id, FingerprintOf(bowler.Name));
        var name = renamed ? NameFactory.Create("Jane", "Doe") : bowler.Name;
        await using var db = fixture.CreateDbContext();

        // Act
        var reset = await Profiles(db).ResetIfChangedAsync(profile, name, ct);

        // Assert
        reset.ShouldBe(renamed);
        profile.Status.ShouldBe(renamed ? TinStatus.Unverified : TinStatus.Verified);
    }

    [Fact(DisplayName = "A profile never checked, or with no SSN now, should not reset")]
    public async Task ResetIfChangedAsync_ShouldDoNothing_WhenNeverCheckedOrNoSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync(withSsn: false);
        var unchecked_ = BowlerTaxProfileFactory.Create(bowler.Id);
        var verified = BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id);
        await using var db = fixture.CreateDbContext();
        var profiles = Profiles(db);

        // Act
        var neverChecked = await profiles.ResetIfChangedAsync(unchecked_, bowler.Name, ct);
        var noSsn = await profiles.ResetIfChangedAsync(verified, bowler.Name, ct);

        // Assert
        neverChecked.ShouldBeFalse();
        noSsn.ShouldBeFalse();
        verified.Status.ShouldBe(TinStatus.Verified);
    }

    [Fact(DisplayName = "Touching a bowler should move their row version")]
    public async Task TouchBowlerAsync_ShouldMoveTheRowVersion()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync();
        await using var db = fixture.CreateDbContext();
        var profiles = Profiles(db);
        var before = (await db.Bowlers.AsNoTracking().SingleAsync(b => b.Id == bowler.Id, ct)).Version;

        // Act
        await profiles.TouchBowlerAsync(bowler.Id, ct);
        var result = await profiles.SaveOrConflictAsync(ct);

        // Assert
        result.IsError.ShouldBeFalse();
        var after = (await db.Bowlers.AsNoTracking().SingleAsync(b => b.Id == bowler.Id, ct)).Version;
        after.ShouldNotBe(before);
    }

    [Fact(DisplayName = "A save should fail when the bowler was renamed after TrackBowlerAsync")]
    public async Task SaveOrConflictAsync_ShouldConflict_WhenRenamedAfterTracking()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync();
        await using var db = fixture.CreateDbContext();
        var profiles = Profiles(db);
        await profiles.TrackBowlerAsync(bowler.Id, ct);

        await using (var other = fixture.CreateDbContext())
        {
            var theirs = await other.Bowlers.SingleAsync(b => b.Id == bowler.Id, ct);
            theirs.ChangeLegalName(NameFactory.Create("Jane", "Doe"));
            await other.SaveChangesAsync(ct);
        }

        // Act
        await profiles.TouchBowlerAsync(bowler.Id, ct);
        var result = await profiles.SaveOrConflictAsync(ct);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.ConcurrentChange);
    }

    [Fact(DisplayName = "A second profile for one bowler should save as a concurrent change")]
    public async Task SaveOrConflictAsync_ShouldConflict_WhenProfileExists()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedBowlerAsync();
        await SeedProfileAsync(BowlerTaxProfileFactory.Create(bowler.Id));
        await using var db = fixture.CreateDbContext();
        db.BowlerTaxProfiles.Add(BowlerTaxProfileFactory.Create(bowler.Id));

        // Act
        var result = await Profiles(db).SaveOrConflictAsync(ct);

        // Assert
        result.FirstError.ShouldBe(TinProfileErrors.ConcurrentChange);
    }

    [Fact(DisplayName = "The profile loads should return differences and pick out website-owned bowlers")]
    public async Task Queries_ShouldFindProfiles()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var owned = await SeedBowlerAsync(legacyId: 501);
        var software = await SeedBowlerAsync(withSsn: false, legacyId: 502);
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(owned.Id);
        profile.RecordDifference(OwnedField.LastName, BowlerTaxProfileFactory.ValidAt);
        await SeedProfileAsync(profile);
        await SeedProfileAsync(BowlerTaxProfileFactory.Create(software.Id));
        await using var db = fixture.CreateDbContext();
        BowlerId[] ids = [owned.Id, software.Id];

        // Act
        var one = await Profiles(db).FindAsync(owned.Id, ct);
        var all = await db.FindTaxProfilesAsync(ids, ct);
        var websiteOwned = await db.FindWebsiteOwnedAsync(ids, ct);
        var legacyIds = await db.ListWebsiteOwnedLegacyIdsAsync(ct);

        // Assert
        one.ShouldNotBeNull().Differences.ShouldHaveSingleItem().Field.ShouldBe(OwnedField.LastName);
        all.Keys.ShouldBe(ids, ignoreOrder: true);
        websiteOwned.ShouldBe([owned.Id]);
        legacyIds.ShouldBe([501]);
    }
}