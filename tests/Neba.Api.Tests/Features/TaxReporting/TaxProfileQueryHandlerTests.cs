using Microsoft.Extensions.Time.Testing;

using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.GetTaxProfile;
using Neba.Api.Features.TaxReporting.GetTaxProfileCounts;
using Neba.Api.Features.TaxReporting.ListTinDifferences;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TaxProfileQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<Bowler> SeedAsync(
        string lastName = "Sample", int number = 1, bool withSsn = false, Func<BowlerId, BowlerTaxProfile>? profile = null)
    {
        var bowler = BowlerFactory.Create(
            id: BowlerId.New(), name: NameFactory.Create("Pat", lastName), websiteId: number, legacyId: number);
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

    private async Task<TaxProfileDto?> ReadAsync(BowlerId bowlerId)
    {
        await using var db = fixture.CreateDbContext();

        return await new GetTaxProfileQueryHandler(db, new SsnOnFile(db), new FakeTimeProvider(BowlerTaxProfileFactory.ValidAt))
            .HandleAsync(new GetTaxProfileQuery { BowlerId = bowlerId }, TestContext.Current.CancellationToken);
    }

    private static BowlerTaxProfile Differing(BowlerId id, int number, params OwnedField[] fields)
    {
        var profile = BowlerTaxProfileFactory.CreateWebsiteOwned(
            id, new(BowlerTaxProfileFactory.ValidPairHash, $"made-up-ssn-hash-{number}"), Guid.CreateVersion7());

        foreach (var field in fields)
        {
            profile.RecordDifference(field, BowlerTaxProfileFactory.ValidAt);
        }

        return profile;
    }

    [Fact(DisplayName = "An unknown bowler should have no record")]
    public async Task GetTaxProfile_ShouldReturnNull_WhenUnknown()
    {
        // Arrange
        var id = BowlerId.New();

        // Act
        var dto = await ReadAsync(id);

        // Assert
        dto.ShouldBeNull();
    }

    [Fact(DisplayName = "A bowler with no profile should be Unverified or No SSN with three tries")]
    public async Task GetTaxProfile_ShouldReturnDefaults_WhenNoProfile()
    {
        // Arrange
        var bowler = await SeedAsync(withSsn: true);
        var noSsn = await SeedAsync(number: 2);

        // Act
        var dto = await ReadAsync(bowler.Id);
        var without = await ReadAsync(noSsn.Id);

        // Assert
        dto.ShouldNotBeNull();
        dto.Status.ShouldBe(TinStatusValues.Unverified);
        dto.Owner.ShouldBe(NameOwnerValues.Software);
        dto.TriesLeft.ShouldBe(3);
        dto.Version.ShouldBe(0u);
        dto.HasSoftwareRecord.ShouldBeTrue();
        without.ShouldNotBeNull().Status.ShouldBe(TinStatusValues.NoSsn);
    }

    [Fact(DisplayName = "An out-of-tries record should say when to try again and why, and that the Software lacks it")]
    public async Task GetTaxProfile_ShouldReturnTriesAndRetryTime()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = BowlerFactory.Create(id: BowlerId.New(), name: NameFactory.Create("Pat", "Spent"), legacyId: null);
        var profile = BowlerTaxProfileFactory.Create(bowler.Id);
        profile.BeginCheck(
            BowlerTaxProfileFactory.ValidFingerprint, BowlerTaxProfileFactory.ValidRequestId, BowlerTaxProfileFactory.ValidAt);
        profile.CapTriesLeft(0);
        profile.FailWithoutSending(BowlerTaxProfileFactory.ValidRequestId, TinCheckCodes.SubmissionRejected);
        profile.CapTriesLeft(0);

        await using (var db = fixture.CreateDbContext())
        {
            db.Bowlers.Add(bowler);
            db.BowlerTaxProfiles.Add(profile);
            await db.SaveChangesAsync(ct);
        }

        // Act
        var dto = await ReadAsync(bowler.Id);

        // Assert
        dto.ShouldNotBeNull();
        dto.TriesLeft.ShouldBe(0);
        dto.CanTryAgainAtUtc.ShouldBe(BowlerTaxProfileFactory.ValidAt + BowlerTaxProfile.RetryWait);
        dto.LastErrorCode.ShouldBe(TinCheckCodes.SubmissionRejected);
        dto.HasSoftwareRecord.ShouldBeFalse();
    }

    [Fact(DisplayName = "A record should carry its verification, differences in field order and newest history first")]
    public async Task GetTaxProfile_ShouldReturnHistoryNewestFirst()
    {
        // Arrange
        var bowler = await SeedAsync(withSsn: true, profile: id =>
        {
            var profile = BowlerTaxProfileFactory.CreateManuallyVerified(id);
            profile.RecordDifference(OwnedField.Ssn, BowlerTaxProfileFactory.ValidAt);
            profile.RecordDifference(OwnedField.FirstName, BowlerTaxProfileFactory.ValidAt);
            profile.ChangeName(
                BowlerTaxProfileFactory.ValidFingerprint, true, "Fixed the case", "staff-1", "staff@example.com",
                BowlerTaxProfileFactory.ValidAt.AddDays(1));

            return profile;
        });

        // Act
        var dto = await ReadAsync(bowler.Id);

        // Assert
        dto.ShouldNotBeNull();
        dto.Status.ShouldBe(TinStatusValues.ManuallyVerified);
        dto.Differences.ShouldBe([OwnedFieldValues.FirstName, OwnedFieldValues.Ssn]);
        dto.Verification.ShouldNotBeNull().Reason.ShouldBe(BowlerTaxProfileFactory.ValidReason);
        dto.History.Select(entry => entry.Action).ShouldBe(
            [TaxProfileActionValues.LegalNameChanged, TaxProfileActionValues.ManuallyVerified]);
        dto.Version.ShouldNotBe(0u);
    }

    [Fact(DisplayName = "The difference list and count should hold each differing bowler once, by name")]
    public async Task ListTinDifferences_ShouldReturnDifferingBowlersByName()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var zed = await SeedAsync("Zed", 1, profile: id => Differing(id, 1, OwnedField.LastName, OwnedField.FirstName));
        var abel = await SeedAsync("Abel", 2, profile: id => Differing(id, 2, OwnedField.Ssn));
        await SeedAsync("Same", 3, profile: id => Differing(id, 3));
        await using var db = fixture.CreateDbContext();

        // Act
        var list = await new ListTinDifferencesQueryHandler(db, new SsnOnFile(db))
            .HandleAsync(new ListTinDifferencesQuery(), ct);
        var count = await new GetTaxProfileCountsQueryHandler(db).HandleAsync(new GetTaxProfileCountsQuery(), ct);

        // Assert
        list.Select(item => item.BowlerId).ShouldBe([abel.Id, zed.Id]);
        list.Last().Fields.ShouldBe([OwnedFieldValues.FirstName, OwnedFieldValues.LastName]);
        list.First().Status.ShouldBe(TinStatusValues.Verified);
        count.ShouldBe(2);
    }
}