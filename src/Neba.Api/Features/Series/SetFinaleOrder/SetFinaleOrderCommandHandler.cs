using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.SetFinaleOrder;

internal sealed class SetFinaleOrderCommandHandler(
        SeriesAdvancement advancement, ILogger<SetFinaleOrderCommandHandler> logger)
    : ICommandHandler<SetFinaleOrderCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(SetFinaleOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, _) => series.SetFinaleOrder(
                command.BowlerIds, command.ConfirmChangeOfficial ? OfficialReset.Confirmed : OfficialReset.Refuse, command.Version),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        if (result.Value.Changed)
        {
            logger.LogFinaleOrderSet(command.SeriesId, result.Value.Version);

            if (result.Value.PayoutsOrStandingsChanged)
            {
                logger.LogFinaleReopened(command.SeriesId, result.Value.Version);
            }
        }

        return Result.Updated;
    }
}