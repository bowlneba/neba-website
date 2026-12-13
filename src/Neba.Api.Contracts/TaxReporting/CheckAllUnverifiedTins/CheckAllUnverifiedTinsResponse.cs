namespace Neba.Api.Contracts.TaxReporting.CheckAllUnverifiedTins;

/// <summary>How many checks were queued.</summary>
public sealed record CheckAllUnverifiedTinsResponse
{
    /// <summary>Bowlers queued to be checked.</summary>
    /// <example>12</example>
    public required int QueuedCount { get; init; }
}
