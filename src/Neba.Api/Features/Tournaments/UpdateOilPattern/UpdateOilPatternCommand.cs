using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed record UpdateOilPatternCommand : ICommand<UpdatedOilPattern>
{
    public required OilPatternId OilPatternId { get; init; }
    public required uint Version { get; init; }
    public required string Name { get; init; }
    public required int Length { get; init; }
    public required decimal Volume { get; init; }
    public required decimal LeftRatio { get; init; }
    public required decimal RightRatio { get; init; }
    public Guid? KegelId { get; init; }
}
