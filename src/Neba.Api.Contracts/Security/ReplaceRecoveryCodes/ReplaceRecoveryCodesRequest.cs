namespace Neba.Api.Contracts.Security.ReplaceRecoveryCodes;

/// <summary>Replaces the recovery codes.</summary>
public sealed record ReplaceRecoveryCodesRequest
{
    /// <summary>The password and code that prove who is asking.</summary>
    public required ReplaceRecoveryCodesInput Proof { get; init; }
}
