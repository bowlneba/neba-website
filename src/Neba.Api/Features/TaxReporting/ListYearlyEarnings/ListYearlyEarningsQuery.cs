using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

/// <summary>Asks for one page of a year's earners, highest total first. Not cached.</summary>
internal sealed record ListYearlyEarningsQuery
    : IQuery<PagedResult<YearlyEarningsListItemDto>>, IPaginationQuery
{
    public required int Year { get; init; }

    public required YearlyEarningsFilter Filter { get; init; }

    /// <summary>A <c>TinStatusValues</c> value, or null for every status.</summary>
    public string? TinStatus { get; init; }

    /// <inheritdoc />
    public required int Page { get; init; }

    /// <inheritdoc />
    public required int PageSize { get; init; }
}