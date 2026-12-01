using ErrorOr;

namespace Neba.Website.Server.Management;

/// <summary>
/// Asks one module at a time for its waiting work, and gives up after <see cref="Limit"/>.
/// </summary>
#pragma warning disable CA1001 // No wait handle is taken, so there is nothing to release, and a late source still needs it.
internal sealed class WaitingWorkLoader(TimeProvider timeProvider, ILogger<WaitingWorkLoader> logger)
{
    internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    // Sources can share a scoped database context, and a context runs one operation at once. This class is scoped too,
    // so one turn covers the first load, every "Try again", and a later visit to Home.
    private readonly SemaphoreSlim _turn = new(1, 1);

    public async Task LoadAsync(WaitingWorkGroup group, CancellationToken cancellationToken)
    {
        group.MarkLoading();

        try
        {
            await WaitForTurnAsync(cancellationToken);

            using var timeout = new CancellationTokenSource(Limit, timeProvider);
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

            // WaitAsync as well as the token: a source that ignores the token must not hold up Home.
            var result = await AskThenEndTurnAsync(group.Source, linked.Token).WaitAsync(linked.Token);

            if (result.IsError)
            {
                logger.LogWaitingWorkFailed(group.ModuleName, result.FirstError.Code);
                group.MarkFailed();
                return;
            }

            group.MarkLoaded(result.Value);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            logger.LogWaitingWorkTimedOut(ex, group.ModuleName);
            group.MarkFailed();
        }
#pragma warning disable CA1031 // One module's failure must not break Home for the others.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            logger.LogWaitingWorkThrew(ex, group.ModuleName);
            group.MarkFailed();
        }
    }

    private async Task WaitForTurnAsync(CancellationToken cancellationToken)
    {
        using var timeout = new CancellationTokenSource(Limit, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        await _turn.WaitAsync(linked.Token);
    }

    // The turn ends when the source does, not when Home stops waiting: until then it may still hold the context.
    private async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> AskThenEndTurnAsync(
        IWaitingWorkSource source, CancellationToken cancellationToken)
    {
        try
        {
            return await source.GetAsync(cancellationToken);
        }
        finally
        {
            _turn.Release();
        }
    }
}
#pragma warning restore CA1001

internal static partial class WaitingWorkLoaderLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not check the waiting work of {ModuleName}: {ErrorCode}")]
    public static partial void LogWaitingWorkFailed(this ILogger<WaitingWorkLoader> logger, string moduleName, string errorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checking the waiting work of {ModuleName} took too long.")]
    public static partial void LogWaitingWorkTimedOut(this ILogger<WaitingWorkLoader> logger, Exception exception, string moduleName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Checking the waiting work of {ModuleName} failed unexpectedly.")]
    public static partial void LogWaitingWorkThrew(this ILogger<WaitingWorkLoader> logger, Exception exception, string moduleName);
}