using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.SetFinaleOrder;

internal sealed record SetFinaleOrderCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }

    public required int Version { get; init; }

    public required IReadOnlyList<BowlerId> BowlerIds { get; init; }

    public required bool ConfirmChangeOfficial { get; init; }
}
