using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.CreatePointsListOverride;

internal sealed class CreatePointsListOverrideCommandHandler(AppDbContext appDbContext, SeriesAdvancement advancement)
    : ICommandHandler<CreatePointsListOverrideCommand, CreatedPointsListOverride>
{
    public async Task<ErrorOr<CreatedPointsListOverride>> HandleAsync(CreatePointsListOverrideCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Any living bowler may be added, so nothing else proves the bowler exists.
        var isDeceased = await appDbContext.Bowlers
            .Where(bowler => bowler.Id == command.BowlerId)
            .Select(bowler => (bool?)bowler.IsDeceased)
            .SingleOrDefaultAsync(cancellationToken);

        if (isDeceased is null)
        {
            return SeriesAdvancementErrors.PointsListBowlerNotFound;
        }

        // Checked before the Series lock: the mark is permanent, so no Series state makes this pick valid
        // (docs/learnings/domain-design.md). A Clear still removes a deceased bowler.
        if (command.Kind == OverrideKind.Add && isDeceased.Value)
        {
            return SeriesAdvancementErrors.BowlerNotSelectable;
        }

        var createdBy = command.CallerUserId.ToString();

        var result = await advancement.RunForJoiningBowlerAsync(
            command.SeriesId,
            command.BowlerId,
            (series, facts, now) => command.Kind == OverrideKind.Add
                ? series.AddToPointsList(command.BowlerId, command.Points ?? 0, command.Reason, createdBy, command.Version, facts, now)
                : series.ClearFromPointsList(command.BowlerId, command.Reason, createdBy, command.Version, facts, now),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError
            ? result.Errors
            : new CreatedPointsListOverride(result.Value.PointsListOverrideId!.Value, result.Value.Version);
    }
}