using FastEndpoints;

namespace Neba.Api.Features.Memberships.ListNonRenewals;

internal sealed class ListNonRenewalsRequest
{
    [BindFrom("year")]
    public int Year { get; set; }

    [BindFrom("page")]
    public int Page { get; set; } = 1;

    [BindFrom("pageSize")]
    public int PageSize { get; set; } = 25;
}
