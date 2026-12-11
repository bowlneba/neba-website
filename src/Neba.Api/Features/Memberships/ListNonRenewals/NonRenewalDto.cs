using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Memberships.ListNonRenewals;

internal sealed record NonRenewalDto
{
    public required BowlerId BowlerId { get; init; }

    public required Name Name { get; init; }

    public required int Tournaments { get; init; }
}
