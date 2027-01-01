using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListSavedFundWinnerFactory
{
    internal static PrizeListSavedFundWinner Create(
        BowlerId? bowlerId = null, int place = 1, decimal amount = 100m, bool isScholarship = false)
        => new(bowlerId ?? BowlerId.New(), place, amount, isScholarship);
}
