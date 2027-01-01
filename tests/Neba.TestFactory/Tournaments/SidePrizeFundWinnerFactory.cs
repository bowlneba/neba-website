using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundWinnerFactory
{
    internal static SidePrizeFundWinner Create(
        BowlerId? bowlerId = null, int? place = null, decimal? amount = null, bool isScholarship = false)
        => SidePrizeFundWinner.Create(SidePrizeFundWinnerDefinitionFactory.Create(bowlerId, place, amount, isScholarship)).Value;
}