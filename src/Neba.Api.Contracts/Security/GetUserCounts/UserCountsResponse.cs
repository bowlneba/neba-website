namespace Neba.Api.Contracts.Security.GetUserCounts;

/// <summary>How many user accounts are waiting on something.</summary>
public sealed record UserCountsResponse
{
    /// <summary>Accounts whose invitation was not accepted.</summary>
    /// <example>2</example>
    public required int InvitationsPending { get; init; }
}
