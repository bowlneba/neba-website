using Neba.Api.BackgroundJobs;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.SaveFinalsReports;

/// <summary>Makes or remakes one finals report's public copy.</summary>
public sealed record SaveFinalsReportJob
    : IBackgroundJob
{
    /// <summary>The tournament.</summary>
    public required TournamentId TournamentId { get; init; }

    /// <summary>The report's address segment.</summary>
    public required string Report { get; init; }

    /// <inheritdoc />
    public string JobName
        => $"{nameof(SaveFinalsReportJob)}: {Report} of {TournamentId}";
}
