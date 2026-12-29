using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Domain;
using Neba.Api.Features.Storage.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A file that belongs to one tournament.</summary>
public sealed class TournamentArtifact : AggregateRoot
{
    private TournamentArtifact() { }

    /// <summary>The artifact's ID.</summary>
    public TournamentArtifactId Id { get; private init; }

    /// <summary>The tournament the file belongs to.</summary>
    public TournamentId TournamentId { get; private init; }

    /// <summary>The squad the file is about, if any.</summary>
    public SquadId? SquadId { get; private set; }

    /// <summary>What the file is called wherever it is listed.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>What the file is about.</summary>
    public ArtifactCategory Category { get; private set; } = null!;

    /// <summary>Who can see the file.</summary>
    public ArtifactAudience Audience { get; private set; } = null!;

    /// <summary>Where the bytes are.</summary>
    public StoredFile File { get; private init; } = null!;

    /// <summary>Who added the file.</summary>
    [PersonalData]
    public string AddedBy { get; private init; } = string.Empty;

    /// <summary>When the file was added.</summary>
    public DateTimeOffset AddedAtUtc { get; private init; }

    /// <summary>Makes a new artifact from a stored file.</summary>
    public static ErrorOr<TournamentArtifact> Create(
        TournamentId tournamentId,
        TournamentArtifactDetails details,
        StoredFile file,
        IReadOnlyCollection<SquadId> tournamentSquadIds,
        string addedBy,
        DateTimeOffset addedAtUtc)
    {
        var artifact = new TournamentArtifact
        {
            Id = TournamentArtifactId.New(),
            TournamentId = tournamentId,
            File = file,
            AddedBy = addedBy,
            AddedAtUtc = addedAtUtc
        };

        var updated = artifact.Update(details, tournamentSquadIds);

        return updated.IsError ? updated.Errors : artifact;
    }

    /// <summary>Changes everything about the artifact but its file.</summary>
    public ErrorOr<Updated> Update(TournamentArtifactDetails details, IReadOnlyCollection<SquadId> tournamentSquadIds)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(tournamentSquadIds);

        var name = details.Name.Trim();

        if (name.Length == 0)
        {
            return TournamentArtifactErrors.NameRequired;
        }

        if (name.Length > TournamentArtifactLimits.MaxNameLength)
        {
            return TournamentArtifactErrors.NameTooLong;
        }

        if (details.SquadId is { } squadId && !tournamentSquadIds.Contains(squadId))
        {
            return TournamentArtifactErrors.SquadNotInTournament;
        }

        Name = name;
        Category = details.Category;
        Audience = details.Audience;
        SquadId = details.SquadId;

        return Result.Updated;
    }
}
