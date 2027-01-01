using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Tournaments;

public static class SidePrizeFundDefinitionFactory
{
    public const string ValidName = "Youth Prize Fund";

    /// <summary>With no arguments: under 18, $100 from NEBA and one place paying it.</summary>
    internal static SidePrizeFundDefinition Create(
        string? name = null,
        int? minimumAge = null,
        int? maximumAge = null,
        Gender? gender = null,
        decimal? nebaMoney = null,
        IReadOnlyCollection<SidePrizeFundContributionDefinition>? contributions = null,
        IReadOnlyCollection<SidePrizeFundPlaceDefinition>? places = null)
    {
        var lines = contributions ?? [];
        var neba = nebaMoney ?? (contributions is null ? 100m : 0m);

        return new(
            name ?? ValidName,
            minimumAge,
            // A fund needs a rule, so one is set only when the caller gave none.
            maximumAge ?? (minimumAge is null && gender is null ? 17 : null),
            gender,
            neba,
            lines,
            places ?? [SidePrizeFundPlaceDefinitionFactory.Create(amount: neba + lines.Sum(c => c.Amount))]);
    }
}
