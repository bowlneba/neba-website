namespace Neba.Api.Contracts.Security.VerifyTwoFactorCode;

/// <summary>Proves the caller holds their second factor now.</summary>
public sealed record VerifyTwoFactorCodeRequest
{
    /// <summary>The code.</summary>
    public required VerifyTwoFactorCodeInput Verification { get; init; }
}
