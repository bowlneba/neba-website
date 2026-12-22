using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.GetOilPatternRecord;

internal sealed record OilPatternRecordDto
{
    public required OilPatternId Id { get; init; }
    public required string Name { get; init; }
    public required int Length { get; init; }
    public required decimal Volume { get; init; }
    public required decimal LeftRatio { get; init; }
    public required decimal RightRatio { get; init; }
    public Guid? KegelId { get; init; }
    public required string LengthCategory { get; init; }
    public required string RatioCategory { get; init; }
    public required uint Version { get; init; }
    public required IReadOnlyCollection<OilPatternTournamentDto> Tournaments { get; init; }
}
