namespace Neba.Api.Contracts.Tournaments.ListSquads;

/// <summary>One squad of a tournament.</summary>
public sealed record SquadResponse
{
    /// <summary>The squad's ID.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2Y</example>
    public required string SquadId { get; init; }

    /// <summary>When the squad starts, with the offset of Eastern time on that day.</summary>
    /// <example>2027-01-09T09:00:00-05:00</example>
    public required DateTimeOffset StartsAt { get; init; }
}
