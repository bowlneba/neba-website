using ErrorOr;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.MakeStageOfficial;

internal sealed class MakeStageOfficialCommandHandler(SeriesAdvancement advancement)
    : ICommandHandler<MakeStageOfficialCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(MakeStageOfficialCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Amounts.Count > 0
            && !command.CallerPermissions.Contains(Permissions.ManagePayouts.Value))
        {
            return SeriesPayoutErrors.AmountsNotAllowed;
        }

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, now) => series.MakeOfficial(command.StageId, command.Version, now, command.Amounts),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError ? result.Errors : Result.Updated;
    }
}