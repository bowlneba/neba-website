using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Domain;
using Neba.Api.Features.Storage.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>A file that belongs to one tournament.</summary>
public sealed class TournamentArtifact : AggregateRoot
{
    /// <summary>Who a saved report is recorded as added by.</summary>
    public const string ReportAuthor = "BowlNEBA";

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
    public StoredFile File { get; private set; } = null!;

    /// <summary>Who added the file.</summary>
    [PersonalData]
    public string AddedBy { get; private init; } = string.Empty;

    /// <summary>When the file was added.</summary>
    public DateTimeOffset AddedAtUtc { get; private set; }

    /// <summary>The report this is the public copy of; null for a file staff added.</summary>
    public FinalsReport? Report { get; private init; }

    /// <summary>When the data behind a saved report changed; null while the copy is up to date.</summary>
    public DateTimeOffset? OutdatedAtUtc { get; private set; }

    /// <summary>The prize list copy this is; null for any other file.</summary>
    public PrizeListCopy? PrizeListCopy { get; private init; }

    /// <summary>A hash of what a prize list copy was made from.</summary>
    public string? SourceFingerprint { get; private set; }

    /// <summary>Makes the first copy of a prize list, under the copy's name, category and audience.</summary>
    public static TournamentArtifact CreateFromPrizeList(
        TournamentId tournamentId, PrizeListCopy copy, StoredFile file, string fingerprint, DateTimeOffset addedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(copy);

        return new()
        {
            Id = TournamentArtifactId.New(),
            TournamentId = tournamentId,
            PrizeListCopy = copy,
            Name = copy.Title,
            Category = copy.Category,
            Audience = copy.Audience,
            File = file,
            SourceFingerprint = fingerprint,
            AddedBy = ReportAuthor,
            AddedAtUtc = addedAtUtc
        };
    }

    /// <summary>Puts a newly made prize list copy in the place of the old one.</summary>
    public void ReplacePrizeListFile(StoredFile file, string fingerprint, DateTimeOffset addedAtUtc)
    {
        ReplaceFile(file, addedAtUtc);
        SourceFingerprint = fingerprint;
    }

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

    /// <summary>Makes the first public copy of a report, under the report's name, among the results.</summary>
    public static TournamentArtifact CreateFromReport(
        TournamentId tournamentId, FinalsReport report, StoredFile file, DateTimeOffset addedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (!report.IsSaved)
        {
            throw new ArgumentException($"A {report.Name} is never saved.", nameof(report));
        }

        var id = TournamentArtifactId.New();

        return new()
        {
            Id = id,
            TournamentId = tournamentId,
            Report = report,
            Name = report.Name,
            Category = ArtifactCategory.Results,
            Audience = ArtifactAudience.Public,
            File = file,
            AddedBy = ReportAuthor,
            AddedAtUtc = addedAtUtc
        };
    }

    /// <summary>
    /// Puts a newly made file in the place of the old one, keeping the ID and whatever name, category and audience
    /// staff have set.
    /// </summary>
    public void ReplaceFile(StoredFile file, DateTimeOffset addedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(file);

        File = file;
        AddedAtUtc = addedAtUtc;
        OutdatedAtUtc = null;
    }

    /// <summary>Records that the copy no longer matches the data.</summary>
    public void MarkOutdated(DateTimeOffset at) => OutdatedAtUtc = at;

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

        if (PrizeListCopy == Domain.PrizeListCopy.Usbc && details.Audience == ArtifactAudience.Public)
        {
            return TournamentArtifactErrors.UsbcCopyStaysStaffOnly;
        }

        Name = name;
        Category = details.Category;
        Audience = details.Audience;
        SquadId = details.SquadId;

        return Result.Updated;
    }
}