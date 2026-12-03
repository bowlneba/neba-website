using FastEndpoints;

namespace Neba.Api;

/// <summary>Tells every cache not to keep the response.</summary>
internal sealed class NoStorePreProcessor<TRequest>
    : IPreProcessor<TRequest>
    where TRequest : notnull
{
    public Task PreProcessAsync(IPreProcessorContext<TRequest> context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);

        context.HttpContext.Response.Headers.CacheControl = "no-store";

        return Task.CompletedTask;
    }
}
