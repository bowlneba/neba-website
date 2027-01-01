using Neba.Api.Features.Sponsors.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One sponsor's money for a side prize fund.</summary>
public sealed record SidePrizeFundContributionDefinition(SponsorId SponsorId, decimal Amount);
