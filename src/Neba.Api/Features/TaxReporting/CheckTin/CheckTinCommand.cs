using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.CheckTin;

internal sealed record CheckTinCommand : ICommand<TinCheckDto>
{
    public required BowlerId BowlerId { get; init; }
}
