using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.ReplaceFinalist;

internal sealed class ReplaceFinalistCommandHandler(
        SeriesAdvancement advancement, ILogger<ReplaceFinalistCommandHandler> logger)
    : ICommandHandler<ReplaceFinalistCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(ReplaceFinalistCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, _) => series.ReplaceFinalist(command.OutgoingBowlerId, command.IncomingBowlerId, command.Version),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        if (result.Value.Changed)
        {
            logger.LogFinalistReplaced(command.SeriesId, command.OutgoingBowlerId, command.IncomingBowlerId, result.Value.Version);
        }

        return Result.Updated;
    }
}
