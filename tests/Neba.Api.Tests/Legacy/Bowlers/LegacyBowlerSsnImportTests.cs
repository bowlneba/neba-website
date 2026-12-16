using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Auditing;
using Neba.Api.BackgroundJobs;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Tests.Encryption;
using Neba.Api.Tests.Features.TaxReporting;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Legacy;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Legacy.Bowlers;

[IntegrationTest]
[Component("Legacy")]
public sealed class LegacyBowlerSsnImportTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const int LegacyId = 100_001;
    private const int OtherLegacyId = 100_002;
    private const string Digits = "923456789";      // shares no run with the legacy ids
    private const string OtherDigits = "934567892";

    private readonly CountingKeyWrapper _wrapper = new(TestBowlerPii.CreateKeyWrapper());
    private readonly RecordingBowlerSsnAuditLog _audit = new();
    private readonly FakeLogger<LegacyBowlerSsnImport> _logger = new();

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    private LegacyBowlerSsnImport CreateImport(AppDbContext db, IKeyedLockProvider? locks = null)
        => new(db, new BowlerSsnStore(db, _audit), LegacySsnSamples.CreateDecryptor(),
            TestBowlerPii.CreateHasher(), TestBowlerPii.CreateEncryptor(_wrapper), _logger,
            new TinProfiles(db, new TinSsnReader(db), TestBowlerPii.CreateHasher(), locks ?? TinTestLocks.Granting().Object),
            TimeProvider.System);

    private async Task<BowlerId> SeedBowlerAsync(int legacyId, string? storedSsn = null)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();
        var bowler = BowlerFactory.Create(legacyId: legacyId);
        db.Set<Bowler>().Add(bowler);
        if (storedSsn is not null)
        {
            db.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id, storedSsn));
        }

        await db.SaveChangesAsync(ct);
        return bowler.Id;
    }

    private async Task<BowlerSsn?> ReadSsnAsync(BowlerId id)
    {
        await using var db = fixture.CreateDbContext();
        return await db.Set<BowlerSsn>().AsNoTracking().SingleOrDefaultAsync(s => s.BowlerId == id, TestContext.Current.CancellationToken);
    }

    private async Task<LegacyBowlerSsnImportResult> ImportAsync(params LegacyBowlerSsnRow[] rows)
    {
        await using var db = fixture.CreateDbContext();
        return await CreateImport(db).ImportAsync(rows, TestContext.Current.CancellationToken);
    }

    private async Task SeedProfileAsync(BowlerTaxProfile profile)
    {
        await using var db = fixture.CreateDbContext();
        db.BowlerTaxProfiles.Add(profile);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<List<OwnedField>> ReadDifferencesAsync()
    {
        await using var db = fixture.CreateDbContext();
        return await db.Set<BowlerTaxDifference>().Select(d => d.Field).ToListAsync(TestContext.Current.CancellationToken);
    }

    [Fact(DisplayName = "ImportAsync should keep an owned SSN, record the difference and clear it when they agree")]
    public async Task ImportAsync_ShouldKeepOwnedSsn()
    {
        // Arrange
        var id = await SeedBowlerAsync(LegacyId, Digits);
        await SeedProfileAsync(BowlerTaxProfileFactory.CreateWebsiteOwned(id));

        // Act
        var differs = await ImportAsync(Row(LegacyId, OtherDigits));
        var recorded = await ReadDifferencesAsync();
        await ImportAsync(Row(LegacyId, Digits));
        var cleared = await ReadDifferencesAsync();

        // Assert
        differs.Kept.ShouldBe(1);
        differs.Replaced.ShouldBe(0);
        (await ReadSsnAsync(id))!.Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
        recorded.ShouldBe([OwnedField.Ssn]);
        cleared.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ImportAsync should reset a check left on the old SSN by a run that stopped after saving the new one")]
    public async Task ImportAsync_ShouldResetStaleProfile_WhenSsnAlreadySaved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedBowlerAsync(LegacyId, Digits);
        await SeedProfileAsync(BowlerTaxProfileFactory.CreateFailed(id));

        // Act
        var result = await ImportAsync(Row(LegacyId, Digits));

        // Assert
        result.Unchanged.ShouldBe(1);
        await using var db = fixture.CreateDbContext();
        var profile = await db.BowlerTaxProfiles.AsNoTracking().SingleAsync(ct);
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.SsnHash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
    }

    [Fact(DisplayName = "PreviewAsync should count an owned SSN as kept and record nothing")]
    public async Task PreviewAsync_ShouldRecordNothing_WhenOwned()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedBowlerAsync(LegacyId, Digits);
        await SeedProfileAsync(BowlerTaxProfileFactory.CreateWebsiteOwned(id));
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).PreviewAsync([Row(LegacyId, OtherDigits)], ct);

        // Assert
        result.Kept.ShouldBe(1);
        (await ReadDifferencesAsync()).ShouldBeEmpty();
    }

    [Fact(DisplayName = "ImportAsync should keep an SSN the website came to own after the chunk was read")]
    public async Task ImportAsync_ShouldKeepSsn_WhenOwnedBeforeTheWrite()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedBowlerAsync(LegacyId, Digits);
        var locks = TinTestLocks.Granting();
        locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await SeedProfileAsync(BowlerTaxProfileFactory.CreateWebsiteOwned(id));
                return new MemoryStream();
            });
        await using var db = fixture.CreateDbContext();
        var import = CreateImport(db, locks.Object);

        // Act
        var result = await import.ImportAsync([Row(LegacyId, OtherDigits)], ct);

        // Assert
        result.Kept.ShouldBe(1);
        result.Replaced.ShouldBe(0);
        (await ReadSsnAsync(id))!.Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
        (await ReadDifferencesAsync()).ShouldBe([OwnedField.Ssn]);
    }

    [Fact(DisplayName = "ImportAsync should record no difference for a bowler returned before the lock was had")]
    public async Task ImportAsync_ShouldRecordNothing_WhenReturnedBeforeTheLock()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedBowlerAsync(LegacyId, Digits);
        await SeedProfileAsync(BowlerTaxProfileFactory.CreateWebsiteOwned(id));
        var locks = TinTestLocks.Granting();
        locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                await using var other = fixture.CreateDbContext();
                var profile = await other.BowlerTaxProfiles.SingleAsync(ct);
                profile.ReturnToSoftware(
                    LegacyId, "Wrong bowler", BowlerTaxProfileFactory.ValidActorId,
                    BowlerTaxProfileFactory.ValidActorName, BowlerTaxProfileFactory.ValidAt);
                await other.SaveChangesAsync(ct);
                return new MemoryStream();
            });
        await using var db = fixture.CreateDbContext();

        // Act
        await CreateImport(db, locks.Object).ImportAsync([Row(LegacyId, OtherDigits)], ct);

        // Assert
        (await ReadDifferencesAsync()).ShouldBeEmpty();
    }

    [Fact(DisplayName = "ImportAsync should fail for a retry when the bowler's lock cannot be had")]
    public async Task ImportAsync_ShouldThrow_WhenLockRefused()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedBowlerAsync(LegacyId);
        var locks = TinTestLocks.Granting();
        locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IDisposable?)null);
        await using var db = fixture.CreateDbContext();
        var import = CreateImport(db, locks.Object);

        // Act
        var exception = await Record.ExceptionAsync(() => import.ImportAsync([Row(LegacyId, Digits)], ct));

        // Assert
        exception.ShouldBeOfType<TimeoutException>();
        (await CountSsnRowsAsync()).ShouldBe(0);
    }

    [Fact(DisplayName = "ImportAsync should reset a software-owned check when the SSN changes")]
    public async Task ImportAsync_ShouldResetProfile_WhenSoftwareOwnedSsnChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedBowlerAsync(LegacyId, Digits);
        var fingerprint = new TinFingerprint(BowlerTaxProfileFactory.ValidPairHash, TestBowlerPii.Hash(Digits).Value);
        await SeedProfileAsync(BowlerTaxProfileFactory.CreateFailed(id, fingerprint));

        // Act
        await ImportAsync(Row(LegacyId, OtherDigits));

        // Assert
        await using var db = fixture.CreateDbContext();
        var profile = await db.BowlerTaxProfiles.AsNoTracking().SingleAsync(ct);
        profile.Status.ShouldBe(TinStatus.Unverified);
        profile.SsnHash.ShouldBe(TestBowlerPii.Hash(OtherDigits).Value);
        profile.AttemptsUsed.ShouldBe((short)0);
    }

    private static LegacyBowlerSsnRow Row(int legacyId, string plaintext)
        => LegacyBowlerSsnRowFactory.Create(legacyId, LegacySsnSamples.Encrypt(plaintext));

    private async Task<int> CountSsnRowsAsync()
    {
        await using var db = fixture.CreateDbContext();
        return await db.Set<BowlerSsn>().CountAsync(TestContext.Current.CancellationToken);
    }

    private sealed class SaveCounter : SaveChangesInterceptor
    {
        private int _saves;

        public int Saves => Volatile.Read(ref _saves);

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _saves);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    [Theory(DisplayName = "ImportAsync should skip a blank SSN with no write, no problem and no vault call")]
    [InlineData(null, TestDisplayName = "Null")]
    [InlineData("", TestDisplayName = "Empty")]
    [InlineData("   ", TestDisplayName = "Whitespace")]
    public async Task ImportAsync_ShouldSkipBlank(string? blank)
    {
        // Arrange
        var id = await SeedBowlerAsync(LegacyId);

        // Act
        var result = await ImportAsync(LegacyBowlerSsnRowFactory.CreateBlank(LegacyId, blank));

        // Assert
        result.Blank.ShouldBe(1);
        result.HasProblems.ShouldBeFalse();
        (await ReadSsnAsync(id)).ShouldBeNull();
        _wrapper.Wraps.ShouldBe(0);
    }

    [Fact(DisplayName = "ImportAsync should save a new SSN for the matching website bowler")]
    public async Task ImportAsync_ShouldSaveNewSsn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var id = await SeedBowlerAsync(LegacyId);

        // Act
        var result = await ImportAsync(Row(LegacyId, Digits));

        // Assert
        result.Added.ShouldBe(1);
        var stored = (await ReadSsnAsync(id)).ShouldNotBeNull();
        stored.Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
        (await TestBowlerPii.CreateEncryptor().DecryptAsync(stored.Ssn.ToEncrypted(), ct)).ShouldBe(Digits);
        _audit.Records.ShouldBe([(id, BowlerSsnChange.Added)]);
    }

    [Theory(DisplayName = "ImportAsync should store the hash of the nine digits whatever separators the Software holds")]
    [InlineData(LegacySsnSamples.NineDigits, TestDisplayName = "Digits only")]
    [InlineData(LegacySsnSamples.Dashes, TestDisplayName = "Dashes")]
    [InlineData(LegacySsnSamples.Spaces, TestDisplayName = "Spaces")]
    public async Task ImportAsync_ShouldNormalize(string softwareValue)
    {
        // Arrange
        var id = await SeedBowlerAsync(LegacyId);

        // Act
        await ImportAsync(LegacyBowlerSsnRowFactory.Create(LegacyId, softwareValue));

        // Assert
        (await ReadSsnAsync(id)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash("900123456").Value);
    }

    [Fact(DisplayName = "ImportAsync should write nothing, wrap nothing and audit nothing when the SSN is unchanged")]
    public async Task ImportAsync_ShouldDoNothing_WhenUnchanged()
    {
        // Arrange
        var id = await SeedBowlerAsync(LegacyId, storedSsn: Digits);

        // Act
        var result = await ImportAsync(Row(LegacyId, Digits));

        // Assert
        result.Unchanged.ShouldBe(1);
        _wrapper.Wraps.ShouldBe(0);
        _wrapper.Unwraps.ShouldBe(0);
        _audit.Records.ShouldBeEmpty();
        (await ReadSsnAsync(id)).ShouldNotBeNull().Ssn.Value.ShouldBe(BowlerSsnFactory.ValidCiphertext);
    }

    [Fact(DisplayName = "ImportAsync should replace a changed SSN and write one audit event")]
    public async Task ImportAsync_ShouldReplace_WhenChanged()
    {
        // Arrange
        var id = await SeedBowlerAsync(LegacyId, storedSsn: OtherDigits);

        // Act
        var result = await ImportAsync(Row(LegacyId, Digits));

        // Assert
        result.Replaced.ShouldBe(1);
        (await ReadSsnAsync(id)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
        _audit.Records.ShouldBe([(id, BowlerSsnChange.Replaced)]);
        _wrapper.Wraps.ShouldBe(1);
    }

    [Theory(DisplayName = "ImportAsync should report a value that will not decrypt as Undecryptable, logging only the id and exception type")]
    [InlineData("not base64!", "FormatException", TestDisplayName = "Not Base64")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=", "CryptographicException", TestDisplayName = "Too short")]
    public async Task ImportAsync_ShouldReportUndecryptable_AndLogIdAndTypeOnly(string softwareValue, string exceptionType)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var bowlerId = await SeedBowlerAsync(LegacyId);
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync([LegacyBowlerSsnRowFactory.Create(LegacyId, softwareValue)], ct);

        // Assert
        var problem = result.Problems.ShouldHaveSingleItem();
        problem.Key.ShouldBe(LegacyBowlerSsnProblem.Undecryptable);
        problem.Value.ShouldBe([LegacyId]);
        (await ReadSsnAsync(bowlerId)).ShouldBeNull();
        var record = _logger.Collector.GetSnapshot().Where(r => r.Level == LogLevel.Warning).ShouldHaveSingleItem();
        record.Exception.ShouldBeNull();
        record.Message.ShouldContain(LegacyId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        record.Message.ShouldContain(exceptionType);
    }

    [Theory(DisplayName = "ImportAsync should report a value that decrypts to anything but nine digits as NotNineDigits")]
    [InlineData("92345678", TestDisplayName = "Eight digits")]
    [InlineData("9234567890", TestDisplayName = "Ten digits")]
    [InlineData("92345678A", TestDisplayName = "A letter")]
    public async Task ImportAsync_ShouldReportNotNineDigits(string plaintext)
    {
        // Arrange
        var id = await SeedBowlerAsync(LegacyId);

        // Act
        var result = await ImportAsync(Row(LegacyId, plaintext));

        // Assert
        var problem = result.Problems.ShouldHaveSingleItem();
        problem.Key.ShouldBe(LegacyBowlerSsnProblem.NotNineDigits);
        problem.Value.ShouldBe([LegacyId]);
        (await ReadSsnAsync(id)).ShouldBeNull();
        _wrapper.Wraps.ShouldBe(0);
    }

    [Fact(DisplayName = "ImportAsync should report a long non-digit value from the old code as NotNineDigits")]
    public async Task ImportAsync_ShouldReportNotNineDigits_ForOldCodeSample()
    {
        // Arrange
        await SeedBowlerAsync(LegacyId);

        // Act
        var result = await ImportAsync(LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.LongerThanOneBlock));

        // Assert
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.NotNineDigits);
    }

    [Fact(DisplayName = "ImportAsync should report an SSN another bowler holds as a duplicate naming the holder, and leave the holder's row alone")]
    public async Task ImportAsync_ShouldReportDuplicate_WhenAnotherBowlerHoldsIt()
    {
        // Arrange
        var holder = await SeedBowlerAsync(OtherLegacyId, storedSsn: Digits);
        var other = await SeedBowlerAsync(LegacyId);

        // Act
        var result = await ImportAsync(Row(LegacyId, Digits));

        // Assert
        result.Duplicates.ShouldHaveSingleItem().ShouldBe(new LegacyBowlerSsnDuplicate(LegacyId, OtherLegacyId));
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.DuplicateOfAnotherBowler);
        (await ReadSsnAsync(other)).ShouldBeNull();
        (await ReadSsnAsync(holder)).ShouldNotBeNull().Ssn.Value.ShouldBe(BowlerSsnFactory.ValidCiphertext);
    }

    [Theory(DisplayName = "ImportAsync should store none and report both rows when two rows in one batch share an SSN no bowler holds, in either order")]
    [InlineData(false, TestDisplayName = "Given order")]
    [InlineData(true, TestDisplayName = "Reversed order")]
    public async Task ImportAsync_ShouldStoreNoneAndReportAll_WhenRowsInOneBatchShareAnUnheldSsn(bool reversed)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var first = await SeedBowlerAsync(LegacyId);
        var second = await SeedBowlerAsync(OtherLegacyId);
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits)),
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt("923-45-6789"))
        ];
        if (reversed)
        {
            Array.Reverse(rows);
        }

        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync(rows, ct);

        // Assert
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.DuplicateOfAnotherBowler);
        result.Problems[LegacyBowlerSsnProblem.DuplicateOfAnotherBowler].ShouldBe([LegacyId, OtherLegacyId], ignoreOrder: true);
        (await ReadSsnAsync(first)).ShouldBeNull();
        (await ReadSsnAsync(second)).ShouldBeNull();
        _wrapper.Wraps.ShouldBe(0);
        _audit.Records.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ImportAsync should let the bowler who already holds an SSN keep it and report the other row in the same batch")]
    public async Task ImportAsync_ShouldKeepHolder_WhenOneRowInBatchAlreadyHoldsIt()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var holder = await SeedBowlerAsync(LegacyId, storedSsn: Digits);
        var other = await SeedBowlerAsync(OtherLegacyId);
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt(Digits)),
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits))
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync(rows, ct);

        // Assert
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.DuplicateOfAnotherBowler);
        result.Problems[LegacyBowlerSsnProblem.DuplicateOfAnotherBowler].ShouldBe([OtherLegacyId]);
        result.Duplicates.ShouldHaveSingleItem().ShouldBe(new LegacyBowlerSsnDuplicate(OtherLegacyId, LegacyId));
        result.Unchanged.ShouldBe(1);
        (await ReadSsnAsync(holder)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash(Digits).Value);
        (await ReadSsnAsync(other)).ShouldBeNull();
    }

    [Fact(DisplayName = "ImportAsync should report a legacy id with no website bowler as NoWebsiteBowler")]
    public async Task ImportAsync_ShouldReportNoWebsiteBowler()
    {
        // Arrange

        // Act
        var result = await ImportAsync(Row(LegacyId, Digits));

        // Assert
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.NoWebsiteBowler);
        (await CountSsnRowsAsync()).ShouldBe(0);
        _wrapper.Wraps.ShouldBe(0);
    }

    [Fact(DisplayName = "ImportAsync should save the good rows when one row is bad")]
    public async Task ImportAsync_ShouldSaveRest_WhenOneRowIsBad()
    {
        // Arrange
        await SeedBowlerAsync(LegacyId);
        await SeedBowlerAsync(OtherLegacyId);
        await SeedBowlerAsync(100_003);

        // Act
        var result = await ImportAsync(
            Row(LegacyId, Digits),
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, "not base64!"),
            Row(100_003, OtherDigits));

        // Assert
        result.Added.ShouldBe(2);
        result.Problems[LegacyBowlerSsnProblem.Undecryptable].ShouldBe([OtherLegacyId]);
        (await CountSsnRowsAsync()).ShouldBe(2);
    }

    [Fact(DisplayName = "ImportAsync should save each SSN on its own, under its bowler's lock")]
    public async Task ImportAsync_ShouldSaveEachSsnOnItsOwn()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Set<Bowler>().AddRange(Enumerable.Range(1, 120).Select(i => BowlerFactory.Create(legacyId: i)));
            await seed.SaveChangesAsync(ct);
        }

        var rows = Enumerable.Range(1, 120)
            .Select(i => LegacyBowlerSsnRowFactory.Create(i, LegacySsnSamples.Encrypt($"9{i:D8}")))
            .ToList();
        var counter = new SaveCounter();
        await using var db = fixture.CreateDbContext(counter);

        // Act
        var result = await CreateImport(db).ImportAsync(rows, ct);

        // Assert
        result.Added.ShouldBe(120);
        counter.Saves.ShouldBe(120);
        _wrapper.Wraps.ShouldBe(120);
        _audit.Records.Count.ShouldBe(120);
        await using var reading = fixture.CreateDbContext();
        (await reading.Set<BowlerSsn>().CountAsync(ct)).ShouldBe(120);
    }

    [Fact(DisplayName = "A dry run should report what it would do and write, wrap and audit nothing")]
    public async Task ImportAsync_ShouldWriteNothing_WhenDryRun()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var fresh = await SeedBowlerAsync(LegacyId);
        var changed = await SeedBowlerAsync(OtherLegacyId, storedSsn: OtherDigits);
        await SeedBowlerAsync(100_003);
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits)),
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt("945678923")),
            LegacyBowlerSsnRowFactory.Create(100_003, LegacySsnSamples.Encrypt("92345678"))
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).PreviewAsync(rows, ct);

        // Assert
        result.Added.ShouldBe(1);
        result.Replaced.ShouldBe(1);
        result.Problems.ShouldHaveSingleItem().Key.ShouldBe(LegacyBowlerSsnProblem.NotNineDigits);
        (await ReadSsnAsync(fresh)).ShouldBeNull();
        (await ReadSsnAsync(changed)).ShouldNotBeNull().Ssn.Hash.ShouldBe(TestBowlerPii.Hash(OtherDigits).Value);
        _wrapper.Wraps.ShouldBe(0);
        _audit.Records.ShouldBeEmpty();
    }

    [Fact(DisplayName = "ImportAsync should never unwrap, since it compares by hash and never decrypts a stored value")]
    public async Task ImportAsync_ShouldNeverUnwrap()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedBowlerAsync(LegacyId);
        await SeedBowlerAsync(OtherLegacyId, storedSsn: OtherDigits);
        await SeedBowlerAsync(100_003, storedSsn: "945678923");
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, LegacySsnSamples.Encrypt(Digits)),        // new
            LegacyBowlerSsnRowFactory.Create(OtherLegacyId, LegacySsnSamples.Encrypt("956789234")), // changed
            LegacyBowlerSsnRowFactory.Create(100_003, LegacySsnSamples.Encrypt("945678923"))      // unchanged
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        await CreateImport(db).ImportAsync(rows, ct);

        // Assert
        _wrapper.Unwraps.ShouldBe(0);
        _wrapper.Wraps.ShouldBe(2);
    }

    [Fact(DisplayName = "ImportAsync should still import a deceased bowler's SSN")]
    public async Task ImportAsync_ShouldImport_WhenBowlerIsDeceased()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Set<Bowler>().Add(BowlerFactory.Create(legacyId: LegacyId, isDeceased: true));
            await seed.SaveChangesAsync(ct);
        }

        // Act
        var result = await ImportAsync(Row(LegacyId, Digits));

        // Assert
        result.Added.ShouldBe(1);
    }

    [Fact(DisplayName = "ImportAsync should count read, blank, unchanged, added and replaced rows")]
    public async Task ImportAsync_ShouldCountEveryOutcome()
    {
        // Arrange
        await SeedBowlerAsync(LegacyId);
        await SeedBowlerAsync(OtherLegacyId, storedSsn: OtherDigits);
        await SeedBowlerAsync(100_003, storedSsn: "945678923");
        await SeedBowlerAsync(100_004);
        await SeedBowlerAsync(100_005);

        // Act
        var result = await ImportAsync(
            Row(LegacyId, Digits),
            Row(OtherLegacyId, OtherDigits),
            Row(100_003, "956789234"),
            LegacyBowlerSsnRowFactory.CreateBlank(100_004),
            Row(100_005, "92345678"));

        // Assert
        result.Read.ShouldBe(5);
        result.Added.ShouldBe(1);
        result.Unchanged.ShouldBe(1);
        result.Replaced.ShouldBe(1);
        result.Blank.ShouldBe(1);
        result.ProblemCount.ShouldBe(1);
        result.DryRun.ShouldBeFalse();
    }

    [Fact(DisplayName = "No log, problem, alert or audit record should hold the SSN, its ciphertexts or its hash")]
    public async Task ImportAsync_ShouldLeakNoSecret()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var written = await SeedBowlerAsync(LegacyId);
        await SeedBowlerAsync(OtherLegacyId, storedSsn: OtherDigits);   // holder for the duplicate
        await SeedBowlerAsync(100_003);
        var writtenCipher = LegacySsnSamples.Encrypt(Digits);
        var duplicateCipher = LegacySsnSamples.Encrypt(OtherDigits);
        var badCipher = LegacySsnSamples.Encrypt("92345678");
        LegacyBowlerSsnRow[] rows =
        [
            LegacyBowlerSsnRowFactory.Create(LegacyId, writtenCipher),
            LegacyBowlerSsnRowFactory.Create(100_003, duplicateCipher),
            LegacyBowlerSsnRowFactory.Create(100_004, badCipher)      // no website bowler
        ];
        await using var db = fixture.CreateDbContext();

        // Act
        var result = await CreateImport(db).ImportAsync(rows, ct);

        // Assert
        var stored = (await ReadSsnAsync(written)).ShouldNotBeNull();
        IReadOnlyCollection<string> secrets =
        [
            .. SsnLeakAssertions.SecretsFor(Digits, writtenCipher, stored.Ssn.Value),
            .. SsnLeakAssertions.SecretsFor(OtherDigits, duplicateCipher),
            .. SsnLeakAssertions.SecretsFor("923456780", badCipher)    // ciphertext only; the digits are not a real hash input
        ];
        SsnLeakAssertions.ShouldHoldNone(_logger.Collector.GetSnapshot(), secrets);
        SsnLeakAssertions.ShouldHoldNone(string.Join(" ", result.Duplicates.Select(d => d.ToString())), secrets);
        SsnLeakAssertions.ShouldHoldNone(result.ToString(), secrets);
        SsnLeakAssertions.ShouldHoldNone(LegacyBowlerSsnAlerts.Create(result), secrets);
        SsnLeakAssertions.ShouldHoldNone(string.Join(" ", _audit.Records.Select(r => r.ToString())), secrets);
        _logger.Collector.GetSnapshot().ShouldAllBe(r => r.Exception == null);
    }
}