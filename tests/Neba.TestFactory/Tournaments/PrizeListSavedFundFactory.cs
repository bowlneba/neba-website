using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListSavedFundFactory
{
    public const string ValidName = "Youth Prize Fund";

    internal static PrizeListSavedFund Create(string? name = null, IReadOnlyList<PrizeListSavedFundWinner>? winners = null)
        => new(name ?? ValidName, winners ?? [PrizeListSavedFundWinnerFactory.Create()]);
}
