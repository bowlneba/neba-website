namespace Neba.Api.Features.Memberships.GetMemberCounts;

internal sealed record MemberStateDto
{
    public required string State { get; init; }

    public required int Count { get; init; }
}
