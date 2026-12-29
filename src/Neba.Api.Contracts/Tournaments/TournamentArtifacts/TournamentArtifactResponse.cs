using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>A file that belongs to a tournament.</summary>
public sealed record TournamentArtifactResponse
{
    /// <summary>The artifact's ID.</summary>
    public required string Id { get; init; }

    /// <summary>What the file is called.</summary>
    public required string Name { get; init; }

    /// <summary>The ArtifactCategory name.</summary>
    public required string Category { get; init; }

    /// <summary>The ArtifactAudience name.</summary>
    public required string Audience { get; init; }

    /// <summary>The file's content type.</summary>
    public required string ContentType { get; init; }

    /// <summary>The file's size in bytes.</summary>
    public required long SizeInBytes { get; init; }

    /// <summary>The squad the file is about, if any.</summary>
    public string? SquadId { get; init; }

    /// <summary>When the file was added.</summary>
    public required DateTimeOffset AddedAtUtc { get; init; }

    /// <summary>Who added the file. Null without Tournaments.ViewArtifacts.</summary>
    [PersonalData]
    public string? AddedBy { get; init; }
}
