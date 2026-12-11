using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.GetMemberCounts;

/// <summary>Asks for a year's members by month and state. Not cached.</summary>
internal sealed record GetMemberCountsQuery : IQuery<MemberCountsDto>
{
    public required int Year { get; init; }

    public required IReadOnlyCollection<string> ExcludedTypes { get; init; }
}
