using Neba.Api.Features.Sponsors.GetSponsorDetail;

namespace Neba.TestFactory.Sponsors;

public static class SponsorDetailSidePrizeFundDtoFactory
{
    public static SponsorDetailSidePrizeFundDto Create(string? tournamentId = null, string? tournamentName = null, DateOnly? startDate = null, string? fundName = null)
        => new()
        {
            TournamentId = tournamentId ?? "01JZ8K3M4N5P6Q7R8S9T0V1W2X",
            TournamentName = tournamentName ?? "Spring Open",
            StartDate = startDate ?? new DateOnly(2026, 10, 17),
            EndDate = startDate?.AddDays(1) ?? new DateOnly(2026, 10, 18),
            FundName = fundName ?? "Youth Prize Fund"
        };
}
