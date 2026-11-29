using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.RecomputeSeriesAdvancement;

internal sealed class RecomputeSeriesAdvancementCommandHandler(SeriesAdvancement advancement)
    : ICommandHandler<RecomputeSeriesAdvancementCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(RecomputeSeriesAdvancementCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunAsync(
            command.SeriesId,
            (series, facts, now) => series.Recompute(
                command.StageId, command.ConfirmResetOfficial ? OfficialReset.Confirmed : OfficialReset.Refuse, command.Version, facts, now),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError ? result.Errors : Result.Updated;
    }
}