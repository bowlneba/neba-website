using Microsoft.AspNetCore.Identity;

namespace Neba.Api.Security.TwoFactor;

internal static class IdentityResultExtensions
{
    extension(IdentityResult result)
    {
        /// <summary>
        /// Identity reports a lost save instead of throwing. Throwing here rolls the transaction back.
        /// </summary>
        public void EnsureSucceeded(string action)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Could not {action}: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
            }
        }
    }
}