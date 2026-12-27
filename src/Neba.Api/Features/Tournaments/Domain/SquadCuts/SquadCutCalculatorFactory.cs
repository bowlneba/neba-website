namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

internal static class SquadCutCalculatorFactory
{
    private static readonly IndividualSquadCutCalculator Individual = new();

    public static ISquadCutCalculator For(TournamentType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        return type.TeamSize == 1
            ? Individual
            : throw new NotSupportedException($"No squad cut calculator for {type.Name} yet.");
    }
}
