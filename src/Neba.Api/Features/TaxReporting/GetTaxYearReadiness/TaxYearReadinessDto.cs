using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting.GetTaxYearReadiness;

internal sealed record TaxYearReadinessDto
{
    public required int Year { get; init; }

    public required bool IsReady { get; init; }

    public required IReadOnlyCollection<ReadinessCheckDto> Checks { get; init; }
}

internal sealed record ReadinessCheckDto
{
    public required string Kind { get; init; }

    public required bool IsWarning { get; init; }

    public required string Message { get; init; }

    public string? SubjectId { get; init; }

    public string? SubjectName { get; init; }

    public required IReadOnlyCollection<ReadinessDetailDto> Details { get; init; }
}

internal sealed record ReadinessDetailDto
{
    public int? LegacyBowlerId { get; init; }

    public BowlerId? BowlerId { get; init; }

    public string? BowlerName { get; init; }

    public string? Step { get; init; }

    public string? Reason { get; init; }

    public int? RowCount { get; init; }

    public DateOnly? Date { get; init; }

    public decimal? Amount { get; init; }
}
