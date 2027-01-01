using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListFundFactory
{
    public const string ValidName = "Youth Prize Fund";

    internal static PrizeListFund Create(string? name = null, IReadOnlyList<PrizeListFundRow>? winners = null)
        => new(name ?? ValidName, winners ?? [PrizeListFundRowFactory.Create()]);
}
