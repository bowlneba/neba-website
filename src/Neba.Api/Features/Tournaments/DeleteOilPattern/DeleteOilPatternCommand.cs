using ErrorOr;

using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.DeleteOilPattern;

internal sealed record DeleteOilPatternCommand : ICommand<Deleted>
{
    public required OilPatternId OilPatternId { get; init; }
}
