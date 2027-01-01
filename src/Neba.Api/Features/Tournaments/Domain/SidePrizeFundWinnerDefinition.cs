using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>One winner of a side prize fund, as staff enter it.</summary>
public sealed record SidePrizeFundWinnerDefinition(BowlerId BowlerId, int Place, decimal Amount, bool IsScholarship);
