using System.Data.Common;
using System.Diagnostics;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Database;
using Neba.Api.Database.Interceptors;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

using Npgsql;

namespace Neba.Api.Tests.Database.Interceptors;

[IntegrationTest]
[Component("LiveUpdates")]
public sealed class LiveUpdateInterceptorTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public ValueTask DisposeAsync()
        => ValueTask.CompletedTask;

    [Fact(DisplayName = "Moving a bowler to another lane should send one message for the tournament")]
    public async Task SaveChangesAsync_ShouldSendOneMessage_WhenLaneChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        var registration = await db.Registrations.SingleAsync(ct);
        registration.UpdateFromLegacy(registration.Status, LaneAssignmentFactory.Create(14, "B"), null);

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Fact(DisplayName = "A payment should send one message for the tournament")]
    public async Task SaveChangesAsync_ShouldSendOneMessage_WhenRegistrationIsPaid()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        var registration = await db.Registrations.SingleAsync(ct);
        registration.UpdateFromLegacy(RegistrationStatus.Paid, registration.LaneAssignment, null);

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Fact(DisplayName = "A removed registration should send one message for the tournament")]
    public async Task SaveChangesAsync_ShouldSendOneMessage_WhenRegistrationIsRemoved()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        db.Remove(await db.Registrations.SingleAsync(ct));

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Fact(DisplayName = "Two registrations in one tournament saved together should send one message")]
    public async Task SaveChangesAsync_ShouldSendOneMessage_WhenTwoRegistrationsShareATournament()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        var (first, second) = (await SeedBowlerAsync(2, ct), await SeedBowlerAsync(3, ct));
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        db.Add(RegistrationFactory.Create(seed.SquadId, first, laneAssignment: LaneAssignmentFactory.Create(13), legacyId: 2));
        db.Add(RegistrationFactory.Create(seed.SquadId, second, laneAssignment: LaneAssignmentFactory.Create(14), legacyId: 3));

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Fact(DisplayName = "Registrations in two tournaments should send one message for each")]
    public async Task SaveChangesAsync_ShouldSendOneMessageEach_WhenTournamentsDiffer()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var one = await SeedAsync(ct);
        var two = await SeedAsync(ct, legacyId: 2);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();

        foreach (var registration in await db.Registrations.ToListAsync(ct))
        {
            registration.UpdateFromLegacy(registration.Status, LaneAssignmentFactory.Create(14, "B"), null);
        }

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldBe([Payload(one.TournamentId), Payload(two.TournamentId)], ignoreOrder: true);
    }

    [Fact(DisplayName = "A changed squad time should send one message for the tournament")]
    public async Task SaveChangesAsync_ShouldSendOneMessage_WhenSquadTimeChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        var tournament = await db.Tournaments.Include(t => t.Squads).SingleAsync(ct);
        tournament.UpdateSquad(seed.SquadId, SquadFactory.ValidBowlingDateTime.AddHours(1), null).IsError.ShouldBeFalse();

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Fact(DisplayName = "A changed side cut should send one message for the tournament")]
    public async Task SaveChangesAsync_ShouldSendOneMessage_WhenSideCutsChange()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        var women = SideCutFactory.Women();
        await using (var setup = CreateDbContext())
        {
            setup.SideCuts.Add(women);
            await setup.SaveChangesAsync(ct);
        }

        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        var tournament = await db.Tournaments.Include(t => t.SideCuts).SingleAsync(ct);
        tournament.SetSideCuts([new(women.Id, 1, 7)]).IsError.ShouldBeFalse();

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Theory(DisplayName = "A tournament that ends or is deleted should send one message")]
    [InlineData("complete", TestDisplayName = "Completed")]
    [InlineData("truncate", TestDisplayName = "Truncated")]
    [InlineData("cancel", TestDisplayName = "Cancelled")]
    [InlineData("delete", TestDisplayName = "Deleted")]
    public async Task SaveChangesAsync_ShouldSendOneMessage_WhenTournamentEnds(string ending)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct, withRegistration: false);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        var tournament = await db.Tournaments.SingleAsync(ct);

        switch (ending)
        {
            case "complete":
                tournament.CompleteTournament(100).IsError.ShouldBeFalse();
                break;
            case "truncate":
                tournament.TruncateTournament().IsError.ShouldBeFalse();
                break;
            case "cancel":
                tournament.CancelTournament().IsError.ShouldBeFalse();
                break;
            default:
                db.Remove(tournament);
                break;
        }

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Fact(DisplayName = "A save that changes only a bowler should send nothing")]
    public async Task SaveChangesAsync_ShouldSendNothing_WhenOnlyABowlerChanges()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        db.Add(BowlerFactory.Create(legacyId: 2));

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A save that fails should send nothing")]
    public async Task SaveChangesAsync_ShouldSendNothing_WhenTheSaveFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        db.Add(RegistrationFactory.Create(seed.SquadId, seed.BowlerId, legacyId: 2));

        // Act
        await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));

        // Assert
        (await probe.HeardAsync(ct)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A rolled back transaction should send nothing")]
    public async Task SaveChangesAsync_ShouldSendNothing_WhenTheTransactionRollsBack()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Remove(await db.Registrations.SingleAsync(ct));
        await db.SaveChangesAsync(ct);

        // Act
        await transaction.RollbackAsync(ct);

        // Assert
        (await probe.HeardAsync(ct)).ShouldBeEmpty();
    }

    [Fact(DisplayName = "A transaction should send after the commit, not before")]
    public async Task SaveChangesAsync_ShouldSendOnCommit_WhenInATransaction()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var seed = await SeedAsync(ct);
        await using var probe = await Probe.StartAsync(fixture.ConnectionString, ct);
        await using var db = CreateDbContext();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Remove(await db.Registrations.SingleAsync(ct));
        await db.SaveChangesAsync(ct);
        var beforeCommit = await probe.HeardAsync(ct);

        // Act
        await transaction.CommitAsync(ct);

        // Assert
        beforeCommit.ShouldBeEmpty();
        (await probe.HeardAsync(ct)).ShouldHaveSingleItem().ShouldBe(Payload(seed.TournamentId));
    }

    [Fact(DisplayName = "A save should still succeed, and log a warning, when the message cannot be sent")]
    public async Task SaveChangesAsync_ShouldSucceedAndWarn_WhenSendingFails()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(ct);
        var logger = new FakeLogger<LiveUpdateInterceptor>();
        await using var db = fixture.CreateDbContext(new LiveUpdateInterceptor(logger), new FailingSend());
        db.Remove(await db.Registrations.SingleAsync(ct));

        // Act
        var saved = await db.SaveChangesAsync(ct);

        // Assert
        saved.ShouldBeGreaterThan(0);
        logger.Collector.GetSnapshot()
            .ShouldContain(record => record.Level == LogLevel.Warning
                && record.Message.StartsWith("A live update could not be sent.", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "A send that hangs should be given up after about two seconds")]
    public async Task SaveChangesAsync_ShouldGiveUp_WhenSendingHangs()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(ct);
        await using var db = fixture.CreateDbContext(
            new LiveUpdateInterceptor(NullLogger<LiveUpdateInterceptor>.Instance), new HangingSend());
        db.Remove(await db.Registrations.SingleAsync(ct));
        var started = Stopwatch.GetTimestamp();

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        Stopwatch.GetElapsedTime(started)
            .ShouldBeInRange(TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(15));
    }

    [Fact(DisplayName = "A send that fails inside a transaction should not stop the commit")]
    public async Task SaveChangesAsync_ShouldStillCommit_WhenSendingFailsInATransaction()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(ct);
        var logger = new FakeLogger<LiveUpdateInterceptor>();
        await using var db = fixture.CreateDbContext(new LiveUpdateInterceptor(logger), new BrokenSend());
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Remove(await db.Registrations.SingleAsync(ct));
        await db.SaveChangesAsync(ct);

        // Act
        await transaction.CommitAsync(ct);

        // Assert
        await using var check = fixture.CreateDbContext();
        (await check.Registrations.AnyAsync(ct)).ShouldBeFalse();
        logger.Collector.GetSnapshot().ShouldContain(record => record.Level == LogLevel.Warning);
    }

    [Theory(DisplayName = "A save inside a transaction should leave no savepoint behind")]
    [InlineData(false, TestDisplayName = "Message sent")]
    [InlineData(true, TestDisplayName = "Message refused")]
    public async Task SaveChangesAsync_ShouldReleaseTheSavepoint_WhenInATransaction(bool sendFails)
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        await SeedAsync(ct);
        var interceptor = new LiveUpdateInterceptor(NullLogger<LiveUpdateInterceptor>.Instance);
        await using var db = sendFails
            ? fixture.CreateDbContext(interceptor, new BrokenSend())
            : fixture.CreateDbContext(interceptor);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.Remove(await db.Registrations.SingleAsync(ct));

        // Act
        await db.SaveChangesAsync(ct);

        // Assert
        // Postgres refuses to roll back to a savepoint that is gone (3B001: no such savepoint).
        var error = await Should.ThrowAsync<PostgresException>(
            () => transaction.RollbackToSavepointAsync("live_update", ct));
        error.SqlState.ShouldBe(PostgresErrorCodes.InvalidSavepointSpecification);
    }

    private static string Payload(TournamentId tournamentId)
        => new LiveUpdate(tournamentId, TournamentChangeKinds.Lanes).ToPayload();

    private AppDbContext CreateDbContext()
        => fixture.CreateDbContext(new LiveUpdateInterceptor(NullLogger<LiveUpdateInterceptor>.Instance));

    private async Task<BowlerId> SeedBowlerAsync(int legacyId, CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();
        var bowler = BowlerFactory.Create(legacyId: legacyId);
        db.Add(bowler);
        await db.SaveChangesAsync(ct);

        return bowler.Id;
    }

    private async Task<Seed> SeedAsync(CancellationToken ct, int legacyId = 1, bool withRegistration = true)
    {
        var bowlerId = await SeedBowlerAsync(legacyId + 1000, ct);
        await using var db = fixture.CreateDbContext();
        var season = SeasonFactory.Create(
            description: $"Season {legacyId}",
            startDate: SeasonFactory.ValidStartDate.AddYears(legacyId - 1),
            endDate: SeasonFactory.ValidEndDate.AddYears(legacyId - 1));
        var tournament = TournamentFactory.Create(
            seasonId: season.Id, squads: [SquadFactory.Create(legacyId: legacyId)]);
        db.Add(season);
        db.Add(tournament);
        await db.SaveChangesAsync(ct);

        // The factory gives each tournament its own copy of the squads.
        var squadId = tournament.Squads.Single().Id;

        if (withRegistration)
        {
            db.Add(RegistrationFactory.Create(
                squadId, bowlerId, status: RegistrationStatus.Reserved, legacyId: legacyId + 500));
            await db.SaveChangesAsync(ct);
        }

        return new Seed(tournament.Id, squadId, bowlerId);
    }

    private sealed record Seed(TournamentId TournamentId, SquadId SquadId, BowlerId BowlerId);

    private sealed class FailingSend : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
            => command.CommandText.Contains("pg_notify", StringComparison.Ordinal)
                ? throw new InvalidOperationException("The message could not be sent.")
                : ValueTask.FromResult(result);
    }

    // Unlike FailingSend, the database itself refuses the statement, which leaves a transaction unusable.
    private sealed class BrokenSend : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("pg_notify", StringComparison.Ordinal))
            {
                command.CommandText = "SELECT no_such_function()";
            }

            return ValueTask.FromResult(result);
        }
    }

    private sealed class HangingSend : DbCommandInterceptor
    {
        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("pg_notify", StringComparison.Ordinal))
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            return result;
        }
    }

    // Listens on its own connection, so it hears what another copy of the API would.
    private sealed class Probe : IAsyncDisposable
    {
        private readonly NpgsqlConnection _connection;
        private readonly List<string> _heard = [];

        private Probe(NpgsqlConnection connection)
        {
            _connection = connection;
            _connection.Notification += (_, e) => _heard.Add(e.Payload);
        }

        public static async Task<Probe> StartAsync(string connectionString, CancellationToken ct)
        {
            var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(ct);
            var probe = new Probe(connection);
            await using var listen = new NpgsqlCommand($"LISTEN {LiveUpdate.Channel}", connection);
            await listen.ExecuteNonQueryAsync(ct);

            return probe;
        }

        // Postgres hands over everything already committed before it answers a query, so no waiting is needed.
        public async Task<IReadOnlyList<string>> HeardAsync(CancellationToken ct)
        {
            await using var command = new NpgsqlCommand("SELECT 1", _connection);
            await command.ExecuteNonQueryAsync(ct);

            return [.. _heard];
        }

        public ValueTask DisposeAsync() => _connection.DisposeAsync();
    }
}