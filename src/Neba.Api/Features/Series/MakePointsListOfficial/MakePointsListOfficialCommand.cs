using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.MakePointsListOfficial;

internal sealed record MakePointsListOfficialCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }

    public required int Version { get; init; }
}