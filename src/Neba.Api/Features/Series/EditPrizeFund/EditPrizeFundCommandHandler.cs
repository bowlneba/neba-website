using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.EditPrizeFund;

internal sealed class EditPrizeFundCommandHandler(
        SeriesAdvancement advancement, ILogger<EditPrizeFundCommandHandler> logger)
    : ICommandHandler<EditPrizeFundCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(EditPrizeFundCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, _) => series.SetPrizeFund(command.Amounts, command.Version),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        if (result.IsError)
        {
            return result.Errors;
        }

        if (result.Value.Changed)
        {
            logger.LogPrizeFundSaved(command.SeriesId, command.Amounts.Count, result.Value.Version);
        }

        return Result.Updated;
    }
}
