using System.Collections.Concurrent;

using Neba.Api.Auditing;
using Neba.Api.Features.Bowlers.Domain;

namespace Neba.TestFactory.Bowlers;

/// <summary>An <see cref="IBowlerSsnAuditLog"/> that keeps what it was told, for store and import tests.</summary>
internal sealed class RecordingBowlerSsnAuditLog : IBowlerSsnAuditLog
{
    private readonly ConcurrentQueue<(BowlerId BowlerId, BowlerSsnChange Change)> _records = new();

    public IReadOnlyList<(BowlerId BowlerId, BowlerSsnChange Change)> Records => [.. _records];

    public Task RecordWrittenAsync(BowlerId bowlerId, BowlerSsnChange change, CancellationToken cancellationToken)
    {
        _records.Enqueue((bowlerId, change));

        return Task.CompletedTask;
    }
}
