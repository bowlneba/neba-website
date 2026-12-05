namespace Neba.Api.Contracts.Security.SignInWithTwoFactor;

/// <summary>The second step of signing in.</summary>
public sealed record SignInWithTwoFactorRequest
{
    /// <summary>The challenge and the code that answers it.</summary>
    public required SignInWithTwoFactorInput SignIn { get; init; }
}
