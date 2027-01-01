using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundBowlerFactory
{
    /// <summary>A 15 year old boy on the default tournament dates.</summary>
    public static readonly DateOnly ValidDateOfBirth = new(2011, 3, 1);

    internal static SidePrizeFundBowler Create(Gender? gender = null, DateOnly? dateOfBirth = null, int? resultPlace = null)
        => new(gender ?? Gender.Male, dateOfBirth ?? ValidDateOfBirth, resultPlace ?? 1);
}
