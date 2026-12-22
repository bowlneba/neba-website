using Neba.Api.Kegel;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed record UpdatedOilPattern
{
    public required IReadOnlyCollection<KegelWarning> Warnings { get; init; }
}
