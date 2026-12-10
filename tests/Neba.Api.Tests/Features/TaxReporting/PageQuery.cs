using Neba.Api.Messaging;

namespace Neba.Api.Tests.Features.TaxReporting;

// A bare page request for reader tests; the use case's own query is built in the endpoint tests.
internal sealed record PageQuery : IPaginationQuery
{
    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 25;
}
