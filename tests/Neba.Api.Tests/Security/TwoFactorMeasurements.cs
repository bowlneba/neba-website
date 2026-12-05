using System.Diagnostics.Metrics;

using Neba.Api.Security;

namespace Neba.Api.Tests.Security;

/// <summary>
/// Collects the two-factor counts recorded while it is alive. The meter is static, so assert that a count is among
/// them, never that it is the only one.
/// </summary>
internal sealed class TwoFactorMeasurements : IDisposable
{
    private readonly List<(string Instrument, Dictionary<string, string?> Tags)> _measurements = [];
    private readonly MeterListener _listener;

    public TwoFactorMeasurements()
    {
        _listener = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == SecurityMetrics.MeterName)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            }
        };

        _listener.SetMeasurementEventCallback<long>((instrument, _, tags, _) =>
        {
            var values = tags.ToArray().ToDictionary(tag => tag.Key, tag => (string?)tag.Value);

            lock (_measurements)
            {
                _measurements.Add((instrument.Name, values));
            }
        });

        _listener.Start();
    }

    /// <summary>The action and result of each change recorded.</summary>
    public IReadOnlyList<(string? Action, string? Result)> Changes
        => Read(SecurityMetrics.TwoFactorChangeCountName, "action");

    /// <summary>The method and result of each second sign-in step recorded.</summary>
    public IReadOnlyList<(string? Method, string? Result)> SignIns
        => Read(SecurityMetrics.TwoFactorSignInCountName, "method");

    public void Dispose() => _listener.Dispose();

    private List<(string?, string?)> Read(string instrument, string firstTag)
    {
        lock (_measurements)
        {
            return [.. _measurements
                .Where(m => m.Instrument == instrument)
                .Select(m => (m.Tags.GetValueOrDefault(firstTag), m.Tags.GetValueOrDefault("result")))];
        }
    }
}
