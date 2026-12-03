using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Series.GetSeriesAdvancement;

internal sealed record SeriesAdvancementDto(
    int Version,
    int TargetField,
    IReadOnlyList<StageAdvancementDto> Stages,
    IReadOnlyList<SeriesPositionDto> Positions)
{
    public AdvancementFinaleDto? Finale { get; init; }

    /// <summary>Null when the Series has no Qualifying Stage.</summary>
    public AdvancementPointsListDto? PointsList { get; init; }
}

internal sealed record AdvancementPointsListDto
{
    public required TournamentId TournamentId { get; init; }
    public required string TournamentName { get; init; }
    public required DateOnly TournamentEndDate { get; init; }
    public required bool IsChosenTournament { get; init; }
    public required string Status { get; init; }
    public required bool IsStale { get; init; }

    /// <summary>Why the chosen tournament can no longer date the list, or null.</summary>
    public string? Problem { get; init; }

    public DateOnly? AsOf { get; init; }

    /// <summary>The vacancies the Qualifying Stages left. Null until all of them have computed.</summary>
    public int? VacancyCount { get; init; }

    public DateTimeOffset? ComputedAt { get; init; }
    public DateTimeOffset? OfficialAt { get; init; }
    public required bool CanMakeOfficial { get; init; }
    public required IReadOnlyList<PointsListEntryDto> Entries { get; init; }
    public required IReadOnlyList<PointsListOverrideDto> Overrides { get; init; }
}

internal sealed record PointsListEntryDto(BowlerId BowlerId, string BowlerName, int Points);

internal sealed record PointsListOverrideDto(
    PointsListOverrideId OverrideId,
    BowlerId BowlerId,
    string BowlerName,
    string Kind,
    int? Points,
    string Reason,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    bool Applied);

internal sealed record AdvancementFinaleDto(
    int FinalistCount, DateTimeOffset? OfficialAt, bool CanReplace, bool CanEnterOrder, bool CanMarkOfficial);

internal sealed record StageAdvancementDto(
    SeriesStageId StageId,
    int Order,
    string Kind,
    string Status,
    bool IsStale,
    bool NeedsSquad,
    DateTimeOffset? ComputedAt,
    bool CanMakeOfficial,
    DateTimeOffset? OfficialAt,
    int? SlotCount,
    int? VacantSlotCount,
    TournamentId TournamentId,
    string TournamentStatus,
    SquadId? ResolvedSquadId,
    IReadOnlyList<FieldEntryDto> Entries,
    IReadOnlyList<AlreadyAdvancedDto> AlreadyAdvanced,
    IReadOnlyList<StageOverrideDto> Overrides,
    IReadOnlyList<SurvivorOutcomeDto> SurvivorOutcomes);

internal sealed record FieldEntryDto(
    BowlerId BowlerId, string BowlerName, SeriesStageId SourceStageId, int? Place, bool ViaOverride);

internal sealed record AlreadyAdvancedDto(
    BowlerId BowlerId, string BowlerName, int Place, SeriesStageId EarlierStageId, int EarlierStageOrder);

internal sealed record StageOverrideDto(
    StageOverrideId OverrideId,
    BowlerId BowlerId,
    string BowlerName,
    string Kind,
    string Reason,
    string CreatedBy,
    DateTimeOffset CreatedAt,
    bool Applied);

internal sealed record SurvivorOutcomeDto(BowlerId BowlerId, string BowlerName, int? BlockTotal, bool Advanced);

internal sealed record SeriesPositionDto(BowlerId BowlerId, string BowlerName, int Position, bool Bowled, bool? IsFinalist, int? TournamentPlace = null)
{
    public required int ComputedPosition { get; init; }

    public int? FinalePosition { get; init; }

    public required string SettledBy { get; init; }

    public decimal? PrizeAmount { get; init; }

    public decimal? PaidAmount { get; init; }

    public required bool CanBeChosen { get; init; }
}