using ErrorOr;

using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.EditPayouts;

internal sealed class EditPayoutsCommandHandler(SeriesAdvancement advancement)
    : ICommandHandler<EditPayoutsCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(EditPayoutsCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var result = await advancement.RunWithoutFactsAsync(
            command.SeriesId,
            (series, _, _) => series.SetPayoutAmounts(command.Amounts, command.Version),
            SeriesAdvancement.AdminLockWait,
            cancellationToken);

        return result.IsError ? result.Errors : Result.Updated;
    }
}
