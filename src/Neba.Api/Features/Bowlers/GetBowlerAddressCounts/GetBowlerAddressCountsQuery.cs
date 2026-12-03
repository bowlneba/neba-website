using Neba.Api.Messaging;

namespace Neba.Api.Features.Bowlers.GetBowlerAddressCounts;

/// <summary>Asks how many living bowlers each address filter holds. Not cached.</summary>
internal sealed record GetBowlerAddressCountsQuery
    : IQuery<BowlerAddressCountsDto>;
