using ErrorOr;

using Neba.Api.BackgroundJobs;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

internal sealed class CheckAllUnverifiedTinsCommandHandler(TinCheckCandidates candidates, IBackgroundJobScheduler scheduler)
    : ICommandHandler<CheckAllUnverifiedTinsCommand, int>
{
    public async Task<ErrorOr<int>> HandleAsync(CheckAllUnverifiedTinsCommand command, CancellationToken cancellationToken)
    {
        var ids = await candidates.ListAsync(command.Year, cancellationToken);

        if (ids.Count > 0)
        {
            scheduler.Enqueue(new CheckAllUnverifiedTinsJob(command.Year));
        }

        return ids.Count;
    }
}
