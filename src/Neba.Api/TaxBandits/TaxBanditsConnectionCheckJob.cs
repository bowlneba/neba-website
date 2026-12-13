using Neba.Api.BackgroundJobs;

namespace Neba.Api.TaxBandits;

/// <summary>
/// Proves TaxBandits still takes our keys by asking for a login token. Sends no name or SSN.
/// </summary>
[NoAutomaticRetry] // The alert comes at once.
internal sealed record TaxBanditsConnectionCheckJob
    : IBackgroundJob
{
    public const string RecurringJobId = "taxbandits-connection-check";

    public string JobName
        => "TaxBandits Connection Check";
}

internal sealed class TaxBanditsConnectionCheckJobHandler(TaxBanditsTokenProvider tokens)
    : IBackgroundJobHandler<TaxBanditsConnectionCheckJob>
{
    public async Task ExecuteAsync(TaxBanditsConnectionCheckJob job, CancellationToken cancellationToken)
    {
        // A new token, never the one held: the held one proves nothing about the keys now.
        var token = await tokens.RequestNewAsync(cancellationToken);

        if (token.IsError)
        {
            // Thrown so DiscordJobFailureFilter alerts. Our own code only.
            throw new InvalidOperationException($"TaxBandits connection check failed: {token.FirstError.Code}.");
        }
    }
}
