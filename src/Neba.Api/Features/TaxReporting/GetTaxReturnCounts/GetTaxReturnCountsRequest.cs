using FastEndpoints;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed record GetTaxReturnCountsRequest
{
    public int Year { get; init; }

    public string Form { get; init; } = string.Empty;
}
