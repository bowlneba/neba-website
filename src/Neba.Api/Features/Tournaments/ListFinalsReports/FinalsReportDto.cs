namespace Neba.Api.Features.Tournaments.ListFinalsReports;

internal sealed record FinalsReportDto
{
    public required string Report { get; init; }
    public required string Name { get; init; }
    public required string Description { get; init; }
    public required string? Version { get; init; }
    public required string? CannotPrintReason { get; init; }
    public required IReadOnlyCollection<string> Warnings { get; init; }
    public required bool CanSave { get; init; }
    public required string? SaveNote { get; init; }
    public required SavedFinalsReportDto? SavedCopy { get; init; }
    public required IReadOnlyCollection<FinalsReportRoundDto> Rounds { get; init; }
}

internal sealed record FinalsReportRoundDto(int Size, string Name, int SheetCount, int UndeterminedCount);

internal sealed record SavedFinalsReportDto(string ArtifactId, DateTimeOffset SavedAtUtc, DateTimeOffset? OutdatedAtUtc);
