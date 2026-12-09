using System.Data.Common;

using EntityFramework.Exceptions.Common;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

using Neba.Api.Database;
using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Tests.Encryption;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Bowlers;

[IntegrationTest]
[Component("Bowlers")]
[Collection<AppDbContextFixture>]
public sealed class BowlerSsnStoreTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private const string SsnA = "900000001";
    private const string SsnB = "900000002";
    private const string SsnC = "900000003";

    private readonly RecordingBowlerSsnAuditLog _auditLog = new();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
        => await fixture.ResetAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<BowlerId> SaveBowlerAsync(int legacyId, string? ssn = null)
    {
        var bowler = BowlerFactory.Create(legacyId: legacyId);
        await using var context = fixture.CreateDbContext();
        context.Bowlers.Add(bowler);
        if (ssn is not null)
        {
            context.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(bowler.Id, ssn));
        }

        await context.SaveChangesAsync(Ct);

        return bowler.Id;
    }

    private async Task<BowlerSsn?> ReloadAsync(BowlerId bowlerId)
    {
        await using var context = fixture.CreateDbContext();

        return await context.Set<BowlerSsn>().AsNoTracking().SingleOrDefaultAsync(s => s.BowlerId == bowlerId, Ct);
    }

    // As production connects. The fixture turns on Include Error Detail, which puts the duplicate hash in the
    // PostgreSQL error; production must never set it.
    private AppDbContext CreateContextWithoutErrorDetail()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.ConnectionString)
            .UseSnakeCaseNamingConvention();
        DatabaseConfiguration.AddInterceptorsThenExceptionProcessor(options);

        return new AppDbContext(options.Options);
    }

    private BowlerSsnStore CreateStore(AppDbContext context)
        => new(context, _auditLog);

    private async Task UpsertAsync(BowlerId bowlerId, EncryptedValue<BowlerPii> value)
    {
        await using var context = fixture.CreateDbContext();
        await CreateStore(context).UpsertAsync([(bowlerId, value)], Ct);
    }

    [Fact(DisplayName = "CompareAsync should return None for a bowler with no SSN on file")]
    public async Task CompareAsync_ShouldReturnNone_WhenNoRow()
    {
        // Arrange
        var id = await SaveBowlerAsync(1);
        await using var context = fixture.CreateDbContext();

        // Act
        var matches = await CreateStore(context).CompareAsync(
            new Dictionary<BowlerId, Hashed<BowlerPii>> { [id] = TestBowlerPii.Hash(SsnA) }, Ct);

        // Assert
        matches[id].ShouldBe(BowlerSsnMatch.None);
    }

    [Fact(DisplayName = "CompareAsync should answer Same, Different and None for every bowler asked, in one call")]
    public async Task CompareAsync_ShouldAnswerEveryBowler()
    {
        // Arrange
        var same = await SaveBowlerAsync(1, SsnA);
        var different = await SaveBowlerAsync(2, SsnB);
        var none = await SaveBowlerAsync(3);
        var capture = new SqlCaptureInterceptor();
        await using var context = fixture.CreateDbContext(capture);

        // Act
        var matches = await CreateStore(context).CompareAsync(
            new Dictionary<BowlerId, Hashed<BowlerPii>>
            {
                [same] = TestBowlerPii.Hash(SsnA),
                [different] = TestBowlerPii.Hash(SsnC),
                [none] = TestBowlerPii.Hash(SsnC)
            },
            Ct);

        // Assert
        matches[same].ShouldBe(BowlerSsnMatch.Same);
        matches[different].ShouldBe(BowlerSsnMatch.Different);
        matches[none].ShouldBe(BowlerSsnMatch.None);
        capture.Commands.ShouldHaveSingleItem();
        capture.AnyCommandNames("ssn_encrypted").ShouldBeFalse();
    }

    [Fact(DisplayName = "CompareAsync and FindHoldersAsync should run no query when asked about nothing")]
    public async Task Reads_ShouldRunNoQuery_WhenInputIsEmpty()
    {
        // Arrange
        var capture = new SqlCaptureInterceptor();
        await using var context = fixture.CreateDbContext(capture);
        var store = CreateStore(context);

        // Act
        var matches = await store.CompareAsync(new Dictionary<BowlerId, Hashed<BowlerPii>>(), Ct);
        var holders = await store.FindHoldersAsync([], Ct);

        // Assert
        matches.ShouldBeEmpty();
        holders.ShouldBeEmpty();
        capture.Commands.ShouldBeEmpty();
    }

    [Fact(DisplayName = "FindHoldersAsync should map each stored hash to its bowler and leave unknown hashes out")]
    public async Task FindHoldersAsync_ShouldMapStoredHashesOnly()
    {
        // Arrange
        var first = await SaveBowlerAsync(1, SsnA);
        var second = await SaveBowlerAsync(2, SsnB);
        await using var context = fixture.CreateDbContext();

        // Act
        var holders = await CreateStore(context).FindHoldersAsync(
            [TestBowlerPii.Hash(SsnA), TestBowlerPii.Hash(SsnB), TestBowlerPii.Hash(SsnC)], Ct);

        // Assert
        holders.Count.ShouldBe(2);
        holders[TestBowlerPii.Hash(SsnA)].ShouldBe(first);
        holders[TestBowlerPii.Hash(SsnB)].ShouldBe(second);
    }

    [Fact(DisplayName = "UpsertAsync should add a row for a bowler with none and record Added after the save")]
    public async Task UpsertAsync_ShouldAddRow_AndRecordAdded()
    {
        // Arrange
        var id = await SaveBowlerAsync(1);

        // Act
        await UpsertAsync(id, BowlerSsnFactory.CreateValue(SsnA));

        // Assert
        var row = await ReloadAsync(id);
        row.ShouldNotBeNull();
        row.Ssn.Hash.ShouldBe(TestBowlerPii.Hash(SsnA).Value);
        _auditLog.Records.ShouldBe([(id, Api.Auditing.BowlerSsnChange.Added)]);
    }

    [Fact(DisplayName = "UpsertAsync should replace both parts of an existing row and record Replaced")]
    public async Task UpsertAsync_ShouldReplaceRow_AndRecordReplaced()
    {
        // Arrange
        var id = await SaveBowlerAsync(1, SsnA);

        // Act
        await UpsertAsync(id, BowlerSsnFactory.CreateValue(SsnB, "c2"));

        // Assert
        var row = await ReloadAsync(id);
        row.ShouldNotBeNull();
        row.Ssn.Hash.ShouldBe(TestBowlerPii.Hash(SsnB).Value);
        row.Ssn.Value.ShouldBe("c2");
        _auditLog.Records.ShouldBe([(id, Api.Auditing.BowlerSsnChange.Replaced)]);
    }

    [Fact(DisplayName = "UpsertAsync should leave no SSN entry tracked after it saves")]
    public async Task UpsertAsync_ShouldClearTracker()
    {
        // Arrange
        var id = await SaveBowlerAsync(1);
        await using var context = fixture.CreateDbContext();

        // Act
        await CreateStore(context).UpsertAsync([(id, BowlerSsnFactory.CreateValue(SsnA))], Ct);

        // Assert
        context.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Fact(DisplayName = "UpsertAsync should refuse to save while another change is pending")]
    public async Task UpsertAsync_ShouldThrow_WhenOtherChangesArePending()
    {
        // Arrange
        var id = await SaveBowlerAsync(1);
        await using var context = fixture.CreateDbContext();
        context.Bowlers.Add(BowlerFactory.Create(legacyId: 2));

        // Act
        var act = () => CreateStore(context).UpsertAsync([(id, BowlerSsnFactory.CreateValue(SsnA))], Ct);

        // Assert
        await act.ShouldThrowAsync<InvalidOperationException>();
        (await ReloadAsync(id)).ShouldBeNull();
        _auditLog.Records.ShouldBeEmpty();
    }

    [Fact(DisplayName = "UpsertAsync should reject the same bowler twice in one call")]
    public async Task UpsertAsync_ShouldThrow_WhenBowlerRepeats()
    {
        // Arrange
        var id = await SaveBowlerAsync(1);
        await using var context = fixture.CreateDbContext();

        // Act
        var act = () => CreateStore(context).UpsertAsync(
            [(id, BowlerSsnFactory.CreateValue(SsnA)), (id, BowlerSsnFactory.CreateValue(SsnB))], Ct);

        // Assert
        await act.ShouldThrowAsync<ArgumentException>();
        (await ReloadAsync(id)).ShouldBeNull();
    }

    [Fact(DisplayName = "UpsertAsync should throw and record no audit event when another bowler already holds the hash")]
    public async Task UpsertAsync_ShouldThrowAndRecordNothing_WhenHashIsTaken()
    {
        // Arrange
        await SaveBowlerAsync(1, SsnA);
        var other = await SaveBowlerAsync(2);
        var value = BowlerSsnFactory.CreateValue(SsnA, "c2-never-in-an-error");
        await using var context = CreateContextWithoutErrorDetail();

        // Act
        var exception = await Should.ThrowAsync<UniqueConstraintException>(
            () => CreateStore(context).UpsertAsync([(other, value)], Ct));

        // Assert
        _auditLog.Records.ShouldBeEmpty();
        SsnLeakAssertions.ShouldHoldNone(exception.ToString(), SsnLeakAssertions.SecretsFor(SsnA, value.Value));
    }

    [Fact(DisplayName = "UpsertAsync should throw when another writer added this bowler's row after it loaded")]
    public async Task UpsertAsync_ShouldThrow_WhenInsertRaceLoses()
    {
        // Arrange
        var id = await SaveBowlerAsync(1);
        var interceptor = new AfterFirstReadInterceptor(async ct =>
        {
            await using var other = fixture.CreateDbContext();
            other.Set<BowlerSsn>().Add(BowlerSsnFactory.Create(id, SsnB));
            await other.SaveChangesAsync(ct);
        });
        await using var context = fixture.CreateDbContext(interceptor);

        // Act
        var act = () => CreateStore(context).UpsertAsync([(id, BowlerSsnFactory.CreateValue(SsnA))], Ct);

        // Assert
        await act.ShouldThrowAsync<UniqueConstraintException>();
        _auditLog.Records.ShouldBeEmpty();
    }

    private sealed class AfterFirstReadInterceptor(Func<CancellationToken, Task> interfere) : DbCommandInterceptor
    {
        private bool _done;

        public override async ValueTask<DbDataReader> ReaderExecutedAsync(
            DbCommand command, CommandExecutedEventData eventData, DbDataReader result,
            CancellationToken cancellationToken = default)
        {
            if (!_done)
            {
                _done = true;
                await interfere(cancellationToken);
            }

            return result;
        }
    }
}