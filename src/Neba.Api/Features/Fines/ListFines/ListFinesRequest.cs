using FastEndpoints;

namespace Neba.Api.Features.Fines.ListFines;

internal sealed class ListFinesRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("status")]
    public string? Status { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}
