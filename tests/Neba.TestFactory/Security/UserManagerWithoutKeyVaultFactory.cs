using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Database;
using Neba.Api.Security.Domain;
using Neba.Api.Security.Infrastructure;
using Neba.Api.Security.TwoFactor;

namespace Neba.TestFactory.Security;

/// <summary>A manager like the registered one, except that its store cannot reach the key vault.</summary>
internal static class UserManagerWithoutKeyVaultFactory
{
    public static UserManager<ApplicationUser> Create(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return ActivatorUtilities.CreateInstance<UserManager<ApplicationUser>>(
            services,
            new EncryptedTwoFactorUserStore(
                services.GetRequiredService<SecurityDbContext>(),
                TestAuthenticatorSecrets.CreateUnavailableEncryptor(),
                TestAuthenticatorSecrets.CreateHasher()));
    }
}