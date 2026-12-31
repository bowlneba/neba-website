namespace Neba.Api.Features.Tournaments.GetPrizeList;

internal sealed record PrizeListDto
{
    public required bool IsOpen { get; init; }
    public required string TournamentType { get; init; }
    public required int TeamSize { get; init; }
    public required DateTimeOffset? SavedAtUtc { get; init; }
    public required IReadOnlyCollection<SidePrizeDto> SidePrizes { get; init; }
    public required IReadOnlyCollection<SidePrizeDto> Suggestions { get; init; }
    public required IReadOnlyCollection<SideCutCandidateDto> SideCutCandidates { get; init; }
    public required IReadOnlyCollection<PrizeBowlerDto> Bowlers { get; init; }
    public required IReadOnlyCollection<PrizeBowlerDto> UnusedEntryHolders { get; init; }
    public required IReadOnlyCollection<PlacePrizeDto> PlacePrizes { get; init; }
    public required SavedCopyDto? PublicCopy { get; init; }
    public required SavedCopyDto? UsbcCopy { get; init; }
    public required bool TitleEligible { get; init; }
    public required decimal? HighSideCutTotal { get; init; }
    public required decimal? DefaultTitleEntryCash { get; init; }
    public required decimal? UnusedEntryAmount { get; init; }
    public required IReadOnlyCollection<TitleWinnerDto> TitleWinners { get; init; }
}

internal sealed record SidePrizeDto(string Kind, string? BallReason, string BowlerId, decimal? Amount, bool IsScholarship);

internal sealed record SideCutCandidateDto(string BowlerId, int Total, string SideCutName);

internal sealed record PrizeBowlerDto(
    string BowlerId, string Name, bool MayTakeScholarship, int? QualifyingTotal, bool IsRemoved);

internal sealed record TitleWinnerDto(string BowlerId, string? EarlierTitleName, DateOnly? EarlierTitleEndDate);

internal sealed record PlacePrizeDto(
    int Place, string BowlerId, string Name, int? QualifyingTotal, int Points, decimal PlaceMoney,
    decimal RecordedMoney, decimal? TitleEntryCash, bool ChampionsEntry, bool IsScholarship);

internal sealed record SavedCopyDto(string ArtifactId, DateTimeOffset MadeAtUtc, bool IsOutOfDate);
