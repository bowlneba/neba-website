namespace Neba.Api.Contracts.Tournaments.TournamentArtifacts;

/// <summary>A staged file, as Add takes it.</summary>
public sealed record TournamentArtifactFile
{
    /// <summary>The container the file was staged in.</summary>
    public required string Container { get; init; }

    /// <summary>The blob path.</summary>
    public required string Path { get; init; }

    /// <summary>The file's content type.</summary>
    public required string ContentType { get; init; }

    /// <summary>The file's size in bytes.</summary>
    public required long SizeInBytes { get; init; }
}
