using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.EditPayouts;

internal sealed record EditPayoutsCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }

    public required int Version { get; init; }

    public required IReadOnlyList<SeriesPayoutAmountDefinition> Amounts { get; init; }
}
