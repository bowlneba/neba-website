using ErrorOr;

using Neba.Api.Contracts.Bowlers;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.Bowlers.Addresses;

internal sealed class BowlerAddressWaitingWork(ApiExecutor executor, IBowlersApi bowlersApi) : IWaitingWorkSource
{
    public ManagementModule Owner => BowlerAddressesModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        var result = await executor.ExecuteAsync(
            "Bowlers", "GetBowlerAddressCounts", bowlersApi.GetBowlerAddressCountsAsync, cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        IReadOnlyCollection<WaitingWork> lines =
        [
            new(result.Value.Unverified,
                "bowler address is not verified",
                "bowler addresses are not verified",
                BowlerAddressesModule.Href()),
            new(result.Value.NotSent,
                "address could not be sent to the software",
                "addresses could not be sent to the software",
                BowlerAddressesModule.Href(BowlerAddressFilterValues.NotSent)),
        ];

        return lines.ToErrorOr();
    }
}
