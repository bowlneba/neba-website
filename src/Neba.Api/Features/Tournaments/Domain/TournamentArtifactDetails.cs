namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What staff say about a tournament artifact.</summary>
public sealed record TournamentArtifactDetails
{
    /// <summary>What the file is called.</summary>
    public required string Name { get; init; }

    /// <summary>What the file is about.</summary>
    public required ArtifactCategory Category { get; init; }

    /// <summary>Who can see the file.</summary>
    public required ArtifactAudience Audience { get; init; }

    /// <summary>The squad the file is about, if any.</summary>
    public SquadId? SquadId { get; init; }
}
