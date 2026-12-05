namespace Neba.Api.Contracts.Security.GetTwoFactorStatus;

/// <summary>The signed-in user's two-factor sign-in status.</summary>
public sealed record GetTwoFactorStatusResponse
{
    /// <summary>Whether two-factor sign-in is on.</summary>
    /// <example>true</example>
    public required bool IsEnabled { get; init; }

    /// <summary>How many unused recovery codes are left.</summary>
    /// <example>10</example>
    public required int RecoveryCodesRemaining { get; init; }
}