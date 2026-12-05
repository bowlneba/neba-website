using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

using Neba.Api.Security.Domain;

namespace Neba.Api.Security;

/// <summary>
/// Token provider for the sign-in challenge: proof that a password was right, while the code is still due.
/// Nothing is stored. Renewing the user's security stamp spends it.
/// </summary>
internal sealed class SignInChallengeTokenProvider(
    IDataProtectionProvider dataProtectionProvider,
    IOptions<SignInChallengeTokenProviderOptions> options,
    ILogger<SignInChallengeTokenProvider> logger)
    : DataProtectorTokenProvider<ApplicationUser>(dataProtectionProvider, options, logger)
{
    /// <summary>
    /// The name the provider is registered under.
    /// </summary>
    public const string ProviderName = "SignInChallenge";

    /// <summary>
    /// The purpose to generate and verify a challenge with.
    /// </summary>
    public const string Purpose = "TwoFactorSignIn";
}

/// <summary>
/// Options for <see cref="SignInChallengeTokenProvider"/>. A separate type keeps its lifespan apart from the default provider's.
/// </summary>
#pragma warning disable S2094 // Empty on purpose: a distinct options type is what gives the challenge its own lifespan.
internal sealed class SignInChallengeTokenProviderOptions : DataProtectionTokenProviderOptions;
#pragma warning restore S2094