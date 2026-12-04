using Neba.Api.Messaging;

namespace Neba.Api.Security.GetUserCounts;

/// <summary>Asks how many accounts are waiting on something. Not cached.</summary>
internal sealed record GetUserCountsQuery
    : IQuery<UserCountsDto>;
