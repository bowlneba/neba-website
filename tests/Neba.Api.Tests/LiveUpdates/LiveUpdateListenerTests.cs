using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Contracts.Tournaments.StreamTournamentChanges;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.LiveUpdates;

using Npgsql;

namespace Neba.Api.Tests.LiveUpdates;

[IntegrationTest]
[Component("LiveUpdates")]
public sealed class LiveUpdateListenerTests : IAsyncLifetime
{
    private const string ApplicationName = "live-update-listener-test";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    private readonly PostgreSqlFixture _postgres = new();
    private readonly LiveUpdateHub _hub = new();
    private readonly FakeLogger<LiveUpdateListener> _logger = new();
    private NpgsqlDataSource _dataSource = null!;
    private LiveUpdateListener _listener = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.InitializeAsync();

        var connectionString = new NpgsqlConnectionStringBuilder(_postgres.ConnectionString)
        {
            ApplicationName = ApplicationName
        };
        _dataSource = NpgsqlDataSource.Create(connectionString.ConnectionString);
        _listener = new LiveUpdateListener(_dataSource, _hub, TimeProvider.System, _logger);
    }

    public async ValueTask DisposeAsync()
    {
        await _listener.StopAsync(CancellationToken.None);
        _listener.Dispose();
        await _dataSource.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact(DisplayName = "A message sent on another connection should reach the tournament's stream")]
    public async Task ExecuteAsync_ShouldPublishToHub_WhenAnotherConnectionSendsAMessage()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        using var subscription = _hub.Subscribe(tournamentId, "test")!;
        await StartListeningAsync(subscription, ct);

        // Act
        await NotifyAsync(LiveUpdateFactory.Create(tournamentId: tournamentId).ToPayload(), ct);

        // Assert
        (await NextAsync(subscription, ct)).ShouldBe(TournamentChangeKinds.Lanes);
        ShouldHaveLogged(LogLevel.Information, "Listening for live updates.");
    }

    [Fact(DisplayName = "A listener that loses its connection should listen again and tell every stream")]
    public async Task ExecuteAsync_ShouldListenAgainAndTellEveryStream_WhenItsConnectionIsTerminated()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        using var subscription = _hub.Subscribe(tournamentId, "test")!;
        await StartListeningAsync(subscription, ct);

        // Act
        await ExecuteAsync(
            $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE application_name = '{ApplicationName}'",
            ct);

        // Assert
        (await NextAsync(subscription, ct)).ShouldBe(TournamentChangeKinds.Lanes);
        await NotifyAsync(LiveUpdateFactory.Create(tournamentId: tournamentId).ToPayload(), ct);
        (await NextAsync(subscription, ct)).ShouldBe(TournamentChangeKinds.Lanes);
        ShouldHaveLogged(LogLevel.Warning, "The live update listener lost its connection; trying again.");
    }

    [Fact(DisplayName = "An unreadable message should be ignored")]
    public async Task ExecuteAsync_ShouldIgnoreTheMessage_WhenItCannotBeRead()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var tournamentId = TournamentId.New();
        using var subscription = _hub.Subscribe(tournamentId, "test")!;
        await StartListeningAsync(subscription, ct);

        // Act
        await NotifyAsync("junk", ct);
        await NotifyAsync(LiveUpdateFactory.Create(tournamentId: tournamentId).ToPayload(), ct);

        // Assert
        (await NextAsync(subscription, ct)).ShouldBe(TournamentChangeKinds.Lanes);
        subscription.Kinds.TryRead(out _).ShouldBeFalse();
        _logger.Collector.GetSnapshot()
            .ShouldContain(record => record.Message == "A live update message could not be read; ignored.");
    }

    private void ShouldHaveLogged(LogLevel level, string message)
        => _logger.Collector.GetSnapshot()
            .ShouldContain(record => record.Level == level && record.Message == message);

    // Once listening, the listener tells every stream that anything may have changed.
    private async Task StartListeningAsync(LiveUpdateHub.Subscription subscription, CancellationToken ct)
    {
        await _listener.StartAsync(ct);
        await NextAsync(subscription, ct);
    }

    private static async Task<string> NextAsync(LiveUpdateHub.Subscription subscription, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(Patience);

        return await subscription.Kinds.ReadAsync(timeout.Token);
    }

    private Task NotifyAsync(string payload, CancellationToken ct)
        => ExecuteAsync($"SELECT pg_notify('{LiveUpdate.Channel}', '{payload}')", ct);

    private async Task ExecuteAsync(string sql, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(_postgres.ConnectionString);
        await connection.OpenAsync(ct);
#pragma warning disable CA2100 // The text is built from this test's own constants.
        await using var command = new NpgsqlCommand(sql, connection);
#pragma warning restore CA2100
        await command.ExecuteNonQueryAsync(ct);
    }
}