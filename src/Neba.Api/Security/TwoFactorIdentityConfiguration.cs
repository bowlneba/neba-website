using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure;

namespace Neba.Api.Security;

/// <summary>
/// Registers what two-factor sign-in changes in Identity. The caller registers the
/// <c>AuthenticatorSecrets</c> encryptor and hasher.
/// </summary>
internal static class TwoFactorIdentityConfiguration
{
    private static readonly TimeSpan SignInChallengeLifespan = TimeSpan.FromMinutes(5);

    extension(IdentityBuilder identity)
    {
        /// <summary>
        /// Call after <c>AddDefaultTokenProviders</c>: the last registration of a provider name wins.
        /// </summary>
        public IdentityBuilder AddTwoFactorSignIn()
        {
            ArgumentNullException.ThrowIfNull(identity);

            identity.Services.TryAddSingleton(TimeProvider.System);

            // A distinct Name gives the challenge its own data-protection purpose.
            identity.Services.Configure<SignInChallengeTokenProviderOptions>(o =>
            {
                o.Name = SignInChallengeTokenProvider.ProviderName;
                o.TokenLifespan = SignInChallengeLifespan;
            });

            return identity
                .AddUserStore<EncryptedTwoFactorUserStore>()
                .AddTokenProvider<SingleUseAuthenticatorTokenProvider>(TokenOptions.DefaultAuthenticatorProvider)
                .AddTokenProvider<SignInChallengeTokenProvider>(SignInChallengeTokenProvider.ProviderName);
        }
    }
}