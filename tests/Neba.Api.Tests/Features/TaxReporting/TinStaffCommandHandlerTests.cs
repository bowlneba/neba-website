using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Caching;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.ChangeLegalName;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.ReturnToSoftware;
using Neba.Api.Features.TaxReporting.VerifyTinManually;
using Neba.Api.Identity;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

using ZiggyCreatures.Caching.Fusion;

namespace Neba.Api.Tests.Features.TaxReporting;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class TinStaffCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int LegacyId = 42;

    private readonly List<EntityState> _bowlerStatesAtSave = [];
    private readonly Mock<ISoftwareBowlerRefresh> _refresh = new(MockBehavior.Strict);
    private readonly FusionCache _cache = new(new FusionCacheOptions());
    private readonly FakeLogger<VerifyTinManuallyCommandHandler> _verifyLogger = new();
    private readonly FakeLogger<ReturnToSoftwareCommandHandler> _returnLogger = new();
    private readonly FakeLogger<ChangeLegalNameCommandHandler> _renameLogger = new();

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        _refresh.Setup(refresh => refresh.Queue(LegacyId));
    }

    public ValueTask DisposeAsync()
    {
        _cache.Dispose();

        return ValueTask.CompletedTask;
    }

    private static TinFingerprint Fingerprint(Bowler bowler)
        => TinPairHash.Compute(TestBowlerPii.CreateHasher(), bowler.Name, TestBowlerPii.Hash(SsnFactory.ValidSsn));

    private async Task<Bowler> SeedAsync(
        Func<Bowler, BowlerTaxProfile>? profile, string lastName = "Smith", bool withSsn = true, int? legacyId = LegacyId)
    {
        var bowler = BowlerFactory.Create(name: NameFactory.Create("David", lastName), legacyId: legacyId);
        await using var db = fixture.CreateDbContext();
        db.Bowlers.Add(bowler);

        if (withSsn)
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id));
        }

        if (profile is not null)
        {
            db.BowlerTaxProfiles.Add(profile(bowler));
        }

        await db.SaveChangesAsync(TestContext.Current.CancellationToken);

        return bowler;
    }

    private Task<Bowler> SeedFailedAsync()
        => SeedAsync(bowler => BowlerTaxProfileFactory.CreateFailed(bowler.Id, Fingerprint(bowler)));

    private Task<Bowler> SeedOwnedAsync(string lastName = "Smith")
        => SeedAsync(bowler => BowlerTaxProfileFactory.CreateWebsiteOwned(bowler.Id, Fingerprint(bowler)), lastName);

    private async Task<BowlerTaxProfile> ReadProfileAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.BowlerTaxProfiles.AsNoTracking().Include(p => p.History)
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private async Task<uint> VersionAsync()
        => (await ReadProfileAsync()).Version;

    private async Task<Bowler> ReadBowlerAsync()
    {
        await using var db = fixture.CreateDbContext();

        return await db.Bowlers.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
    }

    private static ICurrentUserService User()
    {
        var user = new Mock<ICurrentUserService>(MockBehavior.Strict);
        user.SetupGet(u => u.ActorId).Returns(BowlerTaxProfileFactory.ValidActorId);

        return user.Object;
    }

    private static TinProfiles Profiles(AppDbContext db, bool busy)
    {
        var locks = TinTestLocks.Granting();

        if (busy)
        {
            locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IDisposable?)null);
        }

        return new TinProfiles(db, new TinSsnReader(db), TestBowlerPii.CreateHasher(), locks.Object);
    }

    private async Task<ErrorOr.ErrorOr<ErrorOr.Updated>> VerifyAsync(BowlerId id, uint version, bool busy = false)
    {
        await using var db = fixture.CreateDbContext();

        return await new VerifyTinManuallyCommandHandler(db, Profiles(db, busy), User(), TimeProvider.System, _verifyLogger).HandleAsync(
            new VerifyTinManuallyCommand
            {
                BowlerId = id,
                Reason = "Checked the card",
                Version = version,
                PerformedByName = BowlerTaxProfileFactory.ValidActorName,
            },
            TestContext.Current.CancellationToken);
    }

    private async Task<ErrorOr.ErrorOr<ErrorOr.Updated>> ReturnAsync(BowlerId id, uint version, bool busy = false, bool recentCode = true)
    {
        await using var db = fixture.CreateDbContext();

        return await new ReturnToSoftwareCommandHandler(db, Profiles(db, busy), User(), _refresh.Object, TimeProvider.System, _returnLogger)
            .HandleAsync(
                new ReturnToSoftwareCommand
                {
                    BowlerId = id,
                    Reason = "Wrong bowler",
                    Version = version,
                    HasRecentCode = recentCode,
                    PerformedByName = BowlerTaxProfileFactory.ValidActorName,
                },
                TestContext.Current.CancellationToken);
    }

    private async Task<ErrorOr.ErrorOr<ErrorOr.Updated>> RenameAsync(
        BowlerId id, uint version, string lastName, bool busy = false, string? middleName = null, string? nickname = null, bool recentCode = true)
    {
        await using var db = fixture.CreateDbContext();
        var handler = new ChangeLegalNameCommandHandler(
            db, Profiles(db, busy), new TinSsnReader(db), TestBowlerPii.CreateHasher(), User(), _cache, _refresh.Object,
            TimeProvider.System, _renameLogger);
        db.SavingChanges += (_, _) => _bowlerStatesAtSave.AddRange(db.ChangeTracker.Entries<Bowler>().Select(e => e.State));

        return await handler.HandleAsync(
            new ChangeLegalNameCommand
            {
                BowlerId = id,
                FirstName = " David ",
                MiddleName = middleName,
                Nickname = nickname,
                LastName = lastName,
                Reason = "Corrected",
                HasRecentCode = recentCode,
                Version = version,
                PerformedByName = BowlerTaxProfileFactory.ValidActorName,
            },
            TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "Verifying a failed pair should own it, record who and why, and move the bowler's version")]
    public async Task Verify_ShouldMarkManuallyVerified()
    {
        // Arrange
        var bowler = await SeedFailedAsync();
        var before = (await ReadBowlerAsync()).Version;

        // Act
        var result = await VerifyAsync(bowler.Id, await VersionAsync());

        // Assert
        result.IsError.ShouldBeFalse();
        var profile = await ReadProfileAsync();
        profile.Status.ShouldBe(TinStatus.ManuallyVerified);
        profile.Owner.ShouldBe(NameOwner.Website);
        profile.History.ShouldHaveSingleItem().Reason.ShouldBe("Checked the card");
        (await ReadBowlerAsync()).Version.ShouldNotBe(before);
        _verifyLogger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Information);
    }

    [Theory(DisplayName = "A verify that cannot be done should be refused and save nothing")]
    [InlineData("busy", "TaxReporting.TinProfile.Busy", TestDisplayName = "Lock refused")]
    [InlineData("unknown", "TaxReporting.Bowler.NotFound", TestDisplayName = "No such bowler")]
    [InlineData("noProfile", "TaxReporting.TinProfile.NotFailed", TestDisplayName = "No profile")]
    [InlineData("noSsn", "TaxReporting.TinProfile.NotFailed", TestDisplayName = "No SSN")]
    [InlineData("stale", "TaxReporting.TinProfile.ConcurrentChange", TestDisplayName = "Old version")]
    [InlineData("verified", "TaxReporting.TinProfile.NotFailed", TestDisplayName = "Already verified")]
    public async Task Verify_ShouldRefuse(string refusal, string code)
    {
        // Arrange
        var bowler = refusal switch
        {
            "noProfile" => await SeedAsync(profile: null),
            "noSsn" => await SeedAsync(b => BowlerTaxProfileFactory.CreateFailed(b.Id), withSsn: false),
            "verified" => await SeedOwnedAsync(),
            _ => await SeedFailedAsync(),
        };
        var version = refusal == "noProfile" ? 0 : await VersionAsync();

        // Act
        var result = await VerifyAsync(
            refusal == "unknown" ? BowlerId.New() : bowler.Id,
            refusal == "stale" ? version + 1 : version,
            busy: refusal == "busy");

        // Assert
        result.FirstError.Code.ShouldBe(code);

        if (refusal != "noProfile")
        {
            (await ReadProfileAsync()).History.ShouldBeEmpty();
        }
    }

    [Theory(DisplayName = "A legal name change should queue a Software refresh and keep verification only on case")]
    [InlineData("Smith", "Doe", "unverified", TestDisplayName = "New name")]
    [InlineData("Mcdonald", "McDonald", "verified", TestDisplayName = "Case only")]
    public async Task Rename_ShouldQueueRefresh(string oldLast, string newLast, string expectedStatus)
    {
        // Arrange
        var bowler = await SeedOwnedAsync(oldLast);

        // Act
        var result = await RenameAsync(bowler.Id, await VersionAsync(), newLast);

        // Assert
        result.IsError.ShouldBeFalse();
        _refresh.Verify(refresh => refresh.Queue(LegacyId), Times.Once);
        var stored = await ReadBowlerAsync();
        stored.Name.FirstName.ShouldBe("David");
        stored.Name.LastName.ShouldBe(newLast);
        var profile = await ReadProfileAsync();
        profile.Status.ToString().ShouldBe(expectedStatus, StringCompareShould.IgnoreCase);
        profile.Owner.ShouldBe(NameOwner.Website);
        profile.History.ShouldHaveSingleItem().Action.ShouldBe(TaxProfileAction.LegalNameChanged);
        _renameLogger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Information);
    }

    [Fact(DisplayName = "A rename should drop a blank middle name, clear cached bowlers and mark the bowler for the audit")]
    public async Task Rename_ShouldTidyNameAndClearCache()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowler = await SeedOwnedAsync();
        await _cache.SetAsync("bowler-list", "cached", tags: [CacheDescriptors.Bowlers.Tag], token: ct);

        // Act
        var result = await RenameAsync(bowler.Id, await VersionAsync(), "Doe", middleName: "  ");

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadBowlerAsync()).Name.MiddleName.ShouldBeNull();
        (await _cache.TryGetAsync<string>("bowler-list", token: ct)).HasValue.ShouldBeFalse();

        // Name is an owned type: the audit event carries the bowler's id only when the bowler itself is Modified.
        _bowlerStatesAtSave.ShouldBe([EntityState.Modified]);
    }

    [Fact(DisplayName = "A new legal name for a bowler with no profile should hold the name and keep the nickname given")]
    public async Task Rename_ShouldHoldName_WhenNoProfile()
    {
        // Arrange
        var bowler = await SeedAsync(profile: null);

        // Act
        var result = await RenameAsync(bowler.Id, 0, "Doe", nickname: "Davey");

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadBowlerAsync()).Name.Nickname.ShouldBe("Davey");
        var profile = await ReadProfileAsync();
        profile.Owner.ShouldBe(NameOwner.WebsiteName);
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.History.ShouldHaveSingleItem().Action.ShouldBe(TaxProfileAction.LegalNameChanged);
    }

    [Fact(DisplayName = "A nickname change alone should keep the verification")]
    public async Task Rename_ShouldKeepVerification_WhenOnlyNicknameChanges()
    {
        // Arrange
        var bowler = await SeedOwnedAsync();

        // Act
        var result = await RenameAsync(bowler.Id, await VersionAsync(), "Smith", nickname: "Davey");

        // Assert
        result.IsError.ShouldBeFalse();
        (await ReadBowlerAsync()).Name.Nickname.ShouldBe("Davey");
        var profile = await ReadProfileAsync();
        profile.Status.ShouldBe(TinStatus.Verified);
        profile.History.ShouldHaveSingleItem().Action.ShouldBe(TaxProfileAction.NicknameChanged);
    }

    [Fact(DisplayName = "Without a recent code a verified bowler's legal name and owner should not change")]
    public async Task StaffChanges_ShouldNeedACode_WhenVerified()
    {
        // Arrange
        var bowler = await SeedOwnedAsync();
        var version = await VersionAsync();

        // Act
        var renamed = await RenameAsync(bowler.Id, version, "Doe", recentCode: false);
        var returned = await ReturnAsync(bowler.Id, version, recentCode: false);

        // Assert
        renamed.FirstError.ShouldBe(TinProfileErrors.RecentCodeRequired);
        returned.FirstError.ShouldBe(TinProfileErrors.RecentCodeRequired);
        (await ReadBowlerAsync()).Name.LastName.ShouldBe("Smith");
        (await ReadProfileAsync()).History.ShouldBeEmpty();
        _refresh.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A verified bowler's nickname should change without a recent code")]
    public async Task Rename_ShouldChangeNickname_WithoutACode()
    {
        // Arrange
        var bowler = await SeedOwnedAsync();

        // Act
        var result = await RenameAsync(bowler.Id, await VersionAsync(), "Smith", nickname: "Davey", recentCode: false);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "An unverified bowler's name should change and be returned without a recent code")]
    public async Task StaffChanges_ShouldNeedNoCode_WhenNotVerified()
    {
        // Arrange
        var bowler = await SeedFailedAsync();

        // Act
        var renamed = await RenameAsync(bowler.Id, await VersionAsync(), "Doe", recentCode: false);
        var returned = await ReturnAsync(bowler.Id, await VersionAsync(), recentCode: false);

        // Assert
        renamed.IsError.ShouldBeFalse();
        returned.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "A rename of a bowler with no Software record should queue no refresh")]
    public async Task Rename_ShouldQueueNothing_WhenNoSoftwareRecord()
    {
        // Arrange
        var bowler = await SeedAsync(
            b => BowlerTaxProfileFactory.CreateWebsiteOwned(b.Id, Fingerprint(b)), legacyId: null);

        // Act
        var result = await RenameAsync(bowler.Id, await VersionAsync(), "Doe");

        // Assert
        result.IsError.ShouldBeFalse();
        _refresh.Invocations.ShouldBeEmpty();
    }

    [Theory(DisplayName = "A rename that cannot be done should be refused, save nothing and queue nothing")]
    [InlineData("busy", "TaxReporting.TinProfile.Busy", TestDisplayName = "Lock refused")]
    [InlineData("unknown", "TaxReporting.Bowler.NotFound", TestDisplayName = "No such bowler")]
    [InlineData("stale", "TaxReporting.TinProfile.ConcurrentChange", TestDisplayName = "Old version")]
    [InlineData("unchanged", "TaxReporting.TinProfile.NameUnchanged", TestDisplayName = "Same name")]
    [InlineData("noSsn", "TaxReporting.TinProfile.NoSsn", TestDisplayName = "No SSN")]
    public async Task Rename_ShouldRefuse(string refusal, string code)
    {
        // Arrange
        var bowler = refusal switch
        {
            "noSsn" => await SeedAsync(
                b => BowlerTaxProfileFactory.CreateWebsiteOwned(b.Id, Fingerprint(b)), withSsn: false),
            _ => await SeedOwnedAsync(),
        };
        var version = await VersionAsync();

        // Act
        var result = await RenameAsync(
            refusal == "unknown" ? BowlerId.New() : bowler.Id,
            refusal == "stale" ? version + 1 : version,
            refusal == "unchanged" ? "Smith" : "Doe",
            busy: refusal == "busy");

        // Assert
        result.FirstError.Code.ShouldBe(code);
        (await ReadBowlerAsync()).Name.LastName.ShouldBe("Smith");
        _refresh.Invocations.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A return should give the bowler back, keep the tries and queue a Software refresh")]
    public async Task Return_ShouldGiveBackToSoftware()
    {
        // Arrange
        var bowler = await SeedFailedAsync();

        // Act
        var result = await ReturnAsync(bowler.Id, await VersionAsync());

        // Assert
        result.IsError.ShouldBeFalse();
        var profile = await ReadProfileAsync();
        profile.Owner.ShouldBe(NameOwner.Software);
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.AttemptsUsed.ShouldBe((short)1);
        _refresh.Verify(refresh => refresh.Queue(LegacyId), Times.Once);
        _returnLogger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Information);
    }

    [Theory(DisplayName = "A return that cannot be done should be refused and queue nothing")]
    [InlineData("busy", "TaxReporting.TinProfile.Busy", TestDisplayName = "Lock refused")]
    [InlineData("unknown", "TaxReporting.Bowler.NotFound", TestDisplayName = "No such bowler")]
    [InlineData("noSoftwareRecord", "TaxReporting.TinProfile.NoSoftwareRecord", TestDisplayName = "Not in the Software")]
    [InlineData("noProfile", "TaxReporting.TinProfile.NotReturnable", TestDisplayName = "No profile")]
    [InlineData("stale", "TaxReporting.TinProfile.ConcurrentChange", TestDisplayName = "Old version")]
    public async Task Return_ShouldRefuse(string refusal, string code)
    {
        // Arrange
        var bowler = refusal switch
        {
            "noProfile" => await SeedAsync(profile: null),
            "noSoftwareRecord" => await SeedAsync(b => BowlerTaxProfileFactory.CreateFailed(b.Id), legacyId: null),
            _ => await SeedFailedAsync(),
        };
        var version = refusal == "noProfile" ? 0 : await VersionAsync();

        // Act
        var result = await ReturnAsync(
            refusal == "unknown" ? BowlerId.New() : bowler.Id,
            refusal == "stale" ? version + 1 : version,
            busy: refusal == "busy");

        // Assert
        result.FirstError.Code.ShouldBe(code);
        _refresh.Invocations.ShouldBeEmpty();
    }
}