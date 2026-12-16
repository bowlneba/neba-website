using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.TaxReporting.GetTaxFiling;
using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxFiling;

internal sealed record GetTaxFilingRequest
{
    public string Id { get; init; } = string.Empty;
}
