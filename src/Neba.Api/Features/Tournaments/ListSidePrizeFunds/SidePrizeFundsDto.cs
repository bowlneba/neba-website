namespace Neba.Api.Features.Tournaments.ListSidePrizeFunds;

internal sealed record SidePrizeFundsDto(
    bool CanSaveWinners, int TeamSize, DateOnly StartDate, DateOnly EndDate, IReadOnlyCollection<SidePrizeFundDto> Funds);

internal sealed record SidePrizeFundDto(
    string Id, string Name, int? MinimumAge, int? MaximumAge, string? Gender, decimal NebaMoney, decimal Total,
    IReadOnlyCollection<SidePrizeFundContributionDto> Contributions,
    IReadOnlyCollection<SidePrizeFundPlaceDto> Places,
    IReadOnlyCollection<SidePrizeFundWinnerDto> Winners,
    IReadOnlyCollection<SidePrizeFundWinnerDto> Suggestions,
    IReadOnlyCollection<SidePrizeFundBowlerDto> Eligible,
    IReadOnlyCollection<SidePrizeFundBowlerDto> Undecided);

internal sealed record SidePrizeFundContributionDto(string SponsorId, string SponsorName, decimal Amount);

internal sealed record SidePrizeFundPlaceDto(int Place, decimal Amount);

internal sealed record SidePrizeFundWinnerDto(
    string BowlerId, string Name, int Place, decimal Amount, bool IsScholarship, bool IsEligible);

internal sealed record SidePrizeFundBowlerDto(
    string BowlerId, string Name, int ResultPlace, bool MayTakeScholarship, bool StartsAsScholarship);
