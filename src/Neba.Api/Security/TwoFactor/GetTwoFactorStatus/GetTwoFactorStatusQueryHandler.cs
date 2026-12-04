using ErrorOr;

using Microsoft.AspNetCore.Identity;

using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed class GetTwoFactorStatusQueryHandler(UserManager<ApplicationUser> userManager)
    : IQueryHandler<GetTwoFactorStatusQuery, ErrorOr<TwoFactorStatusDto>>
{
    public async Task<ErrorOr<TwoFactorStatusDto>> HandleAsync(
        GetTwoFactorStatusQuery query, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(query.UserId.ToString());

        if (user is null)
        {
            return TwoFactorErrors.UserNotFound;
        }

        return new TwoFactorStatusDto
        {
            IsEnabled = user.TwoFactorEnabled,
            RecoveryCodesRemaining = user.TwoFactorEnabled ? await userManager.CountRecoveryCodesAsync(user) : 0
        };
    }
}