using ErrorOr;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.MakePointsListOfficial;

internal sealed class MakePointsListOfficialCommandHandler(SeriesAdvancement advancement)
    : ICommandHandler<MakePointsListOfficialCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(MakePointsListOfficialCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, now) => series.MakePointsListOfficial(command.Version, now),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError ? result.Errors : Result.Updated;
    }
}
