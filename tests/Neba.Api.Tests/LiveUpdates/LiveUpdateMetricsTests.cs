using System.Diagnostics.Metrics;

using Microsoft.Extensions.Diagnostics.Metrics.Testing;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.LiveUpdates;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.LiveUpdates;

// The meter is shared by the whole process, so nothing else may open a stream while these count.
[CollectionDefinition("LiveUpdateMetrics", DisableParallelization = true)]
public sealed class LiveUpdateMetricsTestScope;

[UnitTest]
[Component("LiveUpdates")]
[Collection("LiveUpdateMetrics")]
public sealed class LiveUpdateMetricsTests
{
    private const string MeterName = "Neba.Api.LiveUpdates";

    [Fact(DisplayName = "A stream should be counted while it is open")]
    public void Subscribe_ShouldCountTheStreamUntilItIsDisposed()
    {
        // Arrange
        using var open = Collect("neba.live_updates.open_streams");
        var hub = new LiveUpdateHub();

        // Act
        var subscription = hub.Subscribe(TournamentId.New(), "10.0.0.1")!;
        subscription.Dispose();
        subscription.Dispose();

        // Assert
        open.GetMeasurementSnapshot().Select(measurement => measurement.Value).ShouldBe([1L, -1L]);
    }

    [Fact(DisplayName = "A received message should be counted with its kind")]
    public void MessageReceived_ShouldCountWithTheKind()
    {
        // Arrange
        using var received = Collect("neba.live_updates.received");

        // Act
        LiveUpdateMetrics.MessageReceived("lanes");

        // Assert
        var measurement = received.GetMeasurementSnapshot().ShouldHaveSingleItem();
        measurement.Value.ShouldBe(1);
        measurement.Tags["kind"].ShouldBe("lanes");
    }

    private static MetricCollector<long> Collect(string instrument)
    {
        // The meter is created with the class, so touch it before looking for it.
        System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(LiveUpdateMetrics).TypeHandle);

        return new MetricCollector<long>(null, MeterName, instrument);
    }
}