using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed record GetPrizeFundQuery
    : IQuery<ErrorOr<PrizeFundDto>>
{
    public required SeriesId SeriesId { get; init; }
}
