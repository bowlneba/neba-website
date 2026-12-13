using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

/// <summary>Asks for one bowler's tax record; null for an unknown bowler. Not cached.</summary>
internal sealed record GetTaxProfileQuery : IQuery<TaxProfileDto?>
{
    public required BowlerId BowlerId { get; init; }
}
