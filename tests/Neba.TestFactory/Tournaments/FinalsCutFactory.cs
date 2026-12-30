using Neba.Api.Features.Tournaments.Domain.FinalsCuts;

namespace Neba.TestFactory.Tournaments;

public static class FinalsCutFactory
{
    /// <summary>A worked out cut: one squad of 24 by default.</summary>
    internal static FinalsCut Create(FinalsCutRules? rules = null, FinalsCutField? field = null)
        => FinalsCutCalculator.Calculate(
            rules ?? new FinalsCutRules(FinalsFieldMethod.RoundedDown, FinalsSideCutMethod.AddSpots, 0),
            field ?? FinalsCutFieldFactory.Create());

    internal static FinalsCut Bogus(int entries, int? seed = null)
        => Create(field: FinalsCutFieldFactory.Bogus(entries, seed));
}
