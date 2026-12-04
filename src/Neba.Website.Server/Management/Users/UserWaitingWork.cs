using ErrorOr;

using Neba.Api.Contracts.Security;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.Users;

internal sealed class UserWaitingWork(ApiExecutor executor, ISecurityApi securityApi) : IWaitingWorkSource
{
    public ManagementModule Owner => UsersModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        var result = await executor.ExecuteAsync(
            "Security", "GetUserCounts", securityApi.GetUserCountsAsync, cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        IReadOnlyCollection<WaitingWork> lines =
        [
            new(result.Value.InvitationsPending,
                "invitation has not been accepted",
                "invitations have not been accepted",
                UsersModule.Href(UsersModule.InvitedStatus)),
        ];

        return lines.ToErrorOr();
    }
}
