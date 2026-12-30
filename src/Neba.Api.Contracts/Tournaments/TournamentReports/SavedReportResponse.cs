namespace Neba.Api.Contracts.Tournaments.TournamentReports;

/// <summary>A report's public copy.</summary>
public sealed record SavedReportResponse
{
    /// <summary>The artifact holding the copy. It stays the same when the copy is remade.</summary>
    /// <example>01JZ8K3M4N5P6Q7R8S9T0V1W2X</example>
    public required string ArtifactId { get; init; }

    /// <summary>When the copy was made.</summary>
    /// <example>2027-07-11T22:40:00Z</example>
    public required DateTimeOffset SavedAtUtc { get; init; }

    /// <summary>When the data behind it changed; null while it is up to date.</summary>
    /// <example>2027-07-11T23:02:00Z</example>
    public DateTimeOffset? OutdatedAtUtc { get; init; }
}
