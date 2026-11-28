using ErrorOr;

using Neba.Api.Contracts.Security;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.MakeFinaleOfficial;

internal sealed class MakeFinaleOfficialCommandHandler(
        SeriesAdvancement advancement, ILogger<MakeFinaleOfficialCommandHandler> logger)
    : ICommandHandler<MakeFinaleOfficialCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(MakeFinaleOfficialCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Amounts.Count > 0
            && !command.CallerPermissions.Contains(Permissions.ManagePayouts.Value))
        {
            return SeriesPayoutErrors.AmountsNotAllowed;
        }

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, now) => series.MakeFinaleOfficial(command.Version, now, command.Amounts),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        if (result.Value.Changed)
        {
            logger.LogFinaleOfficial(command.SeriesId, result.Value.Version);
        }

        return Result.Updated;
    }
}
