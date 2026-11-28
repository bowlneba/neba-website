using ErrorOr;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.RemovePointsListOverride;

internal sealed class RemovePointsListOverrideCommandHandler(SeriesAdvancement advancement)
    : ICommandHandler<RemovePointsListOverrideCommand, Deleted>
{
    public async Task<ErrorOr<Deleted>> HandleAsync(RemovePointsListOverrideCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunAsync(
            command.SeriesId,
            (series, facts, now) => series.RemovePointsListOverride(command.OverrideId, command.Version, facts, now),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError ? result.Errors : Result.Deleted;
    }
}
