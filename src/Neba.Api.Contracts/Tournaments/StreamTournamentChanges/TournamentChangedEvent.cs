namespace Neba.Api.Contracts.Tournaments.StreamTournamentChanges;

/// <summary>Says that something about a tournament changed. It never says what: read it again.</summary>
public sealed record TournamentChangedEvent
{
    /// <summary>The data sent with an event that reports no change.</summary>
    public static TournamentChangedEvent None { get; } = new() { Kind = string.Empty };

    /// <summary>What to read again; one of <see cref="TournamentChangeKinds"/>. Ignore one you do not know.</summary>
    /// <example>lanes</example>
    public required string Kind { get; init; }
}