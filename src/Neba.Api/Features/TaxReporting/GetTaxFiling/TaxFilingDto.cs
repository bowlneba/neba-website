using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxFiling;

internal sealed record TaxFilingDto(
    TaxFilingId Id, string Kind, string State, string? FailureCode, int ReturnCount,
    IReadOnlyCollection<TaxFilingResultDto> Returns);
