using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.ReplaceFinalist;

internal sealed record ReplaceFinalistCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }

    public required int Version { get; init; }

    public required BowlerId OutgoingBowlerId { get; init; }

    public required BowlerId IncomingBowlerId { get; init; }
}
