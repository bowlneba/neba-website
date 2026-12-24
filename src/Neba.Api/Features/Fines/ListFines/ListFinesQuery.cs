using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Fines.ListFines;

internal sealed record ListFinesQuery
    : IQuery<PagedResult<BowlerFineDto>>, IPaginationQuery
{
    public required int Year { get; init; }

    /// <summary>Keeps only fines with this status, or null for all.</summary>
    public FineStatus? Status { get; init; }

    /// <inheritdoc />
    public int Page { get; init; }

    /// <inheritdoc />
    public int PageSize { get; init; }
}
