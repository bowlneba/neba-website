using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Messaging;

namespace Neba.Api.Security.GetUserCounts;

internal sealed class GetUserCountsQueryHandler(SecurityDbContext securityDbContext)
    : IQueryHandler<GetUserCountsQuery, UserCountsDto>
{
    public async Task<UserCountsDto> HandleAsync(GetUserCountsQuery query, CancellationToken cancellationToken)
        => new()
        {
            // An invitation is accepted when the person sets a password, which confirms the email.
            InvitationsPending = await securityDbContext.Users
                .AsNoTracking()
                .CountAsync(user => !user.EmailConfirmed, cancellationToken)
        };
}
