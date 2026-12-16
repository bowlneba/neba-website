using FastEndpoints;

using Neba.Api.Database;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxReturnCounts;

internal sealed record TaxReturnCountsDto(int Rejected, int Error, int Changed);
