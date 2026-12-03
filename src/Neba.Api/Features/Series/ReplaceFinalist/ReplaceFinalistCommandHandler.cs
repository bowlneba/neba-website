using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.ReplaceFinalist;

internal sealed class ReplaceFinalistCommandHandler(
        AppDbContext appDbContext, SeriesAdvancement advancement, ILogger<ReplaceFinalistCommandHandler> logger)
    : ICommandHandler<ReplaceFinalistCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(ReplaceFinalistCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // The page leaves deceased bowlers out; this refuses a stale page or a direct request. Checked before the Series
        // lock: the mark is permanent, so no Series state makes this pick valid (docs/learnings/domain-design.md).
        if (await appDbContext.Bowlers.AnyAsync(
                bowler => bowler.Id == command.IncomingBowlerId && bowler.IsDeceased, cancellationToken))
        {
            return SeriesAdvancementErrors.BowlerNotSelectable;
        }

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