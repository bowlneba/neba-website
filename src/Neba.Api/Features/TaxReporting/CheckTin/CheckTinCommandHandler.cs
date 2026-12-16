using ErrorOr;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.CheckTin;

internal sealed class CheckTinCommandHandler(TinCheckSubmitter submitter, IBackgroundJobScheduler scheduler)
    : ICommandHandler<CheckTinCommand, TinCheckDto>
{
    public async Task<ErrorOr<TinCheckDto>> HandleAsync(CheckTinCommand command, CancellationToken cancellationToken)
    {
        var result = await submitter.SubmitAsync(command.BowlerId, cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        var check = result.Value;

        if (check.Status == TinStatus.Pending)
        {
            scheduler.ScheduleFollowUps();
        }

        return check.Outcome switch
        {
            TinSubmitOutcome.NoCredit => TinProfileErrors.NoCredit,
            TinSubmitOutcome.RateLimited => TinProfileErrors.RateLimited,
            TinSubmitOutcome.NotSent or TinSubmitOutcome.NotPrepared => TinProfileErrors.ServiceUnavailable,
            TinSubmitOutcome.Rejected => TinProfileErrors.SubmissionRejected,
            _ => new TinCheckDto
            {
                Status = check.Status.Name,
                TriesLeft = check.TriesLeft,
                CanTryAgainAtUtc = check.CanTryAgainAtUtc,
            },
        };
    }
}