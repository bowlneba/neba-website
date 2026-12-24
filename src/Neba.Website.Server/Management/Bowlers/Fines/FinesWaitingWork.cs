using ErrorOr;

using Neba.Api.Contracts.Fines;
using Neba.Website.Server.Services;

namespace Neba.Website.Server.Management.Bowlers.Fines;

internal sealed class FinesWaitingWork(ApiExecutor executor, IFinesApi finesApi) : IWaitingWorkSource
{
    public ManagementModule Owner => FinesModule.Module;

    public async Task<ErrorOr<IReadOnlyCollection<WaitingWork>>> GetAsync(CancellationToken cancellationToken)
    {
        var result = await executor.ExecuteAsync("Fines", "GetFineCounts", finesApi.GetFineCountsAsync, cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        IReadOnlyCollection<WaitingWork> lines = [new(result.Value.Unpaid, "unpaid fine", "unpaid fines", FinesModule.UnpaidHref)];

        return lines.ToErrorOr();
    }
}
