using ErrorOr;

using Neba.Api.Contracts.Security;

namespace Neba.Website.Server.Services;

internal static class RecentCodeErrorExtensions
{
    extension(Error error)
    {
        /// <summary>Whether a fresh two-factor code would fix this refusal.</summary>
        public bool IsRecentCodeRequired
            => error.Type == ErrorType.Forbidden && error.Code == AuthenticationMethods.RecentCodeRequiredProblemCode;

        /// <summary>Whether the API refused because the caller sent too many requests.</summary>
        public bool IsTooManyRequests
            => error.Type == ErrorType.Failure && error.Code.EndsWith(".TooManyRequests", StringComparison.Ordinal);
    }
}
