using Neba.Api.Contracts.Tournaments.SidePrizeFunds;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundsResponseFactory
{
    public static SidePrizeFundsResponse Create(
        bool canSaveWinners = false, int teamSize = 1, DateOnly? startDate = null, DateOnly? endDate = null,
        IReadOnlyCollection<SidePrizeFundResponse>? funds = null)
        => new()
        {
            CanSaveWinners = canSaveWinners,
            TeamSize = teamSize,
            StartDate = startDate ?? new DateOnly(2026, 10, 3),
            EndDate = endDate ?? new DateOnly(2026, 10, 4),
            Funds = funds ?? [SidePrizeFundResponseFactory.Create()]
        };
}
