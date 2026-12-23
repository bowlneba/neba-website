using System.Diagnostics.Metrics;

namespace Neba.Api.LiveUpdates;

internal static class LiveUpdateMetrics
{
    private static readonly Meter Meter = new("Neba.Api.LiveUpdates");

    private static readonly UpDownCounter<long> OpenStreams
        = Meter.CreateUpDownCounter<long>("neba.live_updates.open_streams", description: "Live update streams open on this copy.");

    private static readonly Counter<long> Received
        = Meter.CreateCounter<long>("neba.live_updates.received", description: "Live update messages received from Postgres.");

    public static void StreamOpened() => OpenStreams.Add(1);

    public static void StreamClosed() => OpenStreams.Add(-1);

    public static void MessageReceived(string kind) => Received.Add(1, new KeyValuePair<string, object?>("kind", kind));
}
