namespace Neba.Api.Security.GetUserCounts;

internal sealed record UserCountsDto
{
    public required int InvitationsPending { get; init; }
}
