using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.EditPrizeFund;

internal sealed record EditPrizeFundCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }

    public required int Version { get; init; }

    public required IReadOnlyList<SeriesPrizeDefinition> Amounts { get; init; }
}
