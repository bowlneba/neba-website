namespace Neba.Website.Server.Management;

/// <summary>
/// Asks one module for its waiting work, and gives up after <see cref="Limit"/>.
/// </summary>
internal sealed class WaitingWorkLoader(TimeProvider timeProvider, ILogger<WaitingWorkLoader> logger)
{
    internal static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    public async Task LoadAsync(WaitingWorkGroup group, CancellationToken cancellationToken)
    {
        group.MarkLoading();

        using var timeout = new CancellationTokenSource(Limit, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);

        try
        {
            // WaitAsync as well as the token: a source that ignores the token must not hold up Home.
            var result = await group.Source.GetAsync(linked.Token).WaitAsync(linked.Token);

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
}

internal static partial class WaitingWorkLoaderLogMessages
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not check the waiting work of {ModuleName}: {ErrorCode}")]
    public static partial void LogWaitingWorkFailed(this ILogger<WaitingWorkLoader> logger, string moduleName, string errorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Checking the waiting work of {ModuleName} took too long.")]
    public static partial void LogWaitingWorkTimedOut(this ILogger<WaitingWorkLoader> logger, Exception exception, string moduleName);

    [LoggerMessage(Level = LogLevel.Error, Message = "Checking the waiting work of {ModuleName} failed unexpectedly.")]
    public static partial void LogWaitingWorkThrew(this ILogger<WaitingWorkLoader> logger, Exception exception, string moduleName);
}