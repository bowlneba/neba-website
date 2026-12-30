namespace Neba.Api.Features.Tournaments.SaveFinalsReport;

internal sealed record SavedFinalsReportDto
{
    public required string ArtifactId { get; init; }
    public required DateTimeOffset SavedAtUtc { get; init; }
    public required DateTimeOffset? OutdatedAtUtc { get; init; }
}
