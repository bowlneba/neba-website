using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.CreateStageOverride;

internal sealed class CreateStageOverrideCommandHandler(AppDbContext appDbContext, SeriesAdvancement advancement)
    : ICommandHandler<CreateStageOverrideCommand, CreatedStageOverride>
{
    public async Task<ErrorOr<CreatedStageOverride>> HandleAsync(CreateStageOverrideCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        // Checked before the Series lock: the mark is permanent, so no Series state makes this pick valid
        // (docs/learnings/domain-design.md).
        if (command.Kind == OverrideKind.Add
            && await appDbContext.Bowlers.AnyAsync(bowler => bowler.Id == command.BowlerId && bowler.IsDeceased, cancellationToken))
        {
            return SeriesAdvancementErrors.BowlerNotSelectable;
        }

        var createdBy = command.CallerUserId.ToString();

        var result = await advancement.RunAsync(
            command.SeriesId,
            (series, facts, now) => command.Kind == OverrideKind.Add
                ? series.AddOverride(command.StageId, command.BowlerId, command.Reason, createdBy, command.Version, facts, now)
                : series.ClearSlot(command.StageId, command.BowlerId, command.Reason, createdBy, command.Version, facts, now),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError
            ? result.Errors
            : new CreatedStageOverride(result.Value.OverrideId!.Value, result.Value.Version);
    }
}