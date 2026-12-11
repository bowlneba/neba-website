using System.Reflection;

using FastEndpoints;

using Microsoft.AspNetCore.Http.Metadata;

namespace Neba.Api.Tests.TestSupport;

internal static class SummaryResponseTypes
{
    /// <summary>
    /// The typed response a summary declares for a status code. FastEndpoints keeps the list internal.
    /// </summary>
    public static IProducesResponseTypeMetadata ResponseType(this EndpointSummary summary, int statusCode)
    {
        var property = typeof(EndpointSummary).GetProperty("ProducesMetas", BindingFlags.Instance | BindingFlags.NonPublic)
            .ShouldNotBeNull();

        return ((IEnumerable<IProducesResponseTypeMetadata>)property.GetValue(summary)!)
            .Single(meta => meta.StatusCode == statusCode);
    }
}