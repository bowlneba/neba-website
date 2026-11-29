using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.RecomputePointsList;

internal sealed class RecomputePointsListCommandHandler(SeriesAdvancement advancement)
    : ICommandHandler<RecomputePointsListCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(RecomputePointsListCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunAsync(
            command.SeriesId,
            (series, facts, now) => series.RecomputePointsList(
                command.ConfirmResetOfficial ? OfficialReset.Confirmed : OfficialReset.Refuse, command.Version, facts, now),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError ? result.Errors : Result.Updated;
    }
}