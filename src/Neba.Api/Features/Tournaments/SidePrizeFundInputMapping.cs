using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Sponsors.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments;

internal static class SidePrizeFundInputMapping
{
    extension(SidePrizeFundInput input)
    {
        public SidePrizeFundDefinition ToDefinition()
            => new(
                input.Name,
                input.MinimumAge,
                input.MaximumAge,
                input.Gender is { } gender ? Gender.FromValue(gender) : null,
                input.NebaMoney,
                [.. input.Contributions.Select(c => new SidePrizeFundContributionDefinition(new SponsorId(c.SponsorId), c.Amount))],
                [.. input.Places.Select(p => new SidePrizeFundPlaceDefinition(p.Place, p.Amount))]);
    }
}