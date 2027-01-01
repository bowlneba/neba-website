using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>What staff enter for a side prize fund: its name, who can win, its money and its places.</summary>
public sealed record SidePrizeFundDefinition(
    string Name, int? MinimumAge, int? MaximumAge, Gender? Gender,
    decimal NebaMoney,
    IReadOnlyCollection<SidePrizeFundContributionDefinition> Contributions,
    IReadOnlyCollection<SidePrizeFundPlaceDefinition> Places);
