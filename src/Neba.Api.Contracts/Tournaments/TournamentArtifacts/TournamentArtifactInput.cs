namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>What staff say about a tournament artifact.</summary>
public sealed record TournamentArtifactInput
{
    /// <summary>What the file is called.</summary>
    public required string Name { get; init; }

    /// <summary>An ArtifactCategoryValues value.</summary>
    public required int Category { get; init; }

    /// <summary>An ArtifactAudienceValues value.</summary>
    public required int Audience { get; init; }

    /// <summary>The squad the file is about, if any.</summary>
    public string? SquadId { get; init; }
}
