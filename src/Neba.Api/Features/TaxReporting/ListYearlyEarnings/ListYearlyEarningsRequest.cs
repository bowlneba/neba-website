using FastEndpoints;

using Neba.Api.Contracts.TaxReporting;

namespace Neba.Api.Features.TaxReporting.ListYearlyEarnings;

internal sealed class ListYearlyEarningsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("filter")]
    public string Filter { get; set; } = YearlyEarningsFilterValues.All;

    [BindFrom("tinStatus")]
    public string? TinStatus { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}