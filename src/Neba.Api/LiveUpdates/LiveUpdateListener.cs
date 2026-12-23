using Npgsql;

namespace Neba.Api.LiveUpdates;

/// <summary>
/// Listens for messages from every copy of the API, over one Postgres connection of its own.
/// </summary>
internal sealed class LiveUpdateListener(
    NpgsqlDataSource dataSource,
    LiveUpdateHub hub,
    TimeProvider timeProvider,
    ILogger<LiveUpdateListener> logger)
    : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    // A connection that only waits never notices that the other end is gone, so ask now and then.
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(30);
    private const int PingTimeoutSeconds = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ListenAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // Live updates must come back after any failure, and must never stop the API.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                logger.LogListenerDisconnected(ex);
            }

            await Task.Delay(RetryDelay, timeProvider, stoppingToken);
        }
    }

    private async Task ListenAsync(CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        connection.Notification += OnNotification;

        await using (var listen = new NpgsqlCommand($"LISTEN {LiveUpdate.Channel}", connection))
        {
            await listen.ExecuteNonQueryAsync(ct);
        }

        logger.LogListening();

        // Postgres does not replay what was sent while nobody listened.
        hub.PublishEverything();

        await using var ping = new NpgsqlCommand("SELECT 1", connection) { CommandTimeout = PingTimeoutSeconds };

        while (!ct.IsCancellationRequested)
        {
            if (!await connection.WaitAsync(PingInterval, ct))
            {
                await ping.ExecuteNonQueryAsync(ct);
            }
        }
    }

    private void OnNotification(object sender, NpgsqlNotificationEventArgs e)
    {
        if (LiveUpdate.FromPayload(e.Payload) is not { } update)
        {
            logger.LogUnreadableMessage();
            return;
        }

        LiveUpdateMetrics.MessageReceived(update.Kind);
        hub.Publish(update);
    }
}

internal static partial class LiveUpdateListenerLogMessages
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Listening for live updates.")]
    public static partial void LogListening(this ILogger<LiveUpdateListener> logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The live update listener lost its connection; trying again.")]
    public static partial void LogListenerDisconnected(this ILogger<LiveUpdateListener> logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "A live update message could not be read; ignored.")]
    public static partial void LogUnreadableMessage(this ILogger<LiveUpdateListener> logger);
}
