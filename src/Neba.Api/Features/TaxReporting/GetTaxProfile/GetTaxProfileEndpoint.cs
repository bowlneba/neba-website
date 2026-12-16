using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.GetTaxProfile;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.GetTaxProfile;

internal sealed class GetTaxProfileEndpoint(
    IQueryHandler<GetTaxProfileQuery, TaxProfileDto?> queryHandler)
    : Endpoint<GetTaxProfileRequest, TaxProfileResponse>
{
    public override void Configure()
    {
        Get("{bowlerId}");
        Group<TaxProfilesEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxProfiles")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewTaxReadiness.PolicyName);
        PreProcessor<NoStorePreProcessor<GetTaxProfileRequest>>();

        Description(description => description
            .WithName("GetTaxProfile")
            .WithTags("Admin")
            .Produces<TaxProfileResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetTaxProfileRequest req, CancellationToken ct)
    {
        var dto = await queryHandler.HandleAsync(
            new GetTaxProfileQuery { BowlerId = new BowlerId(req.BowlerId) }, ct);

        if (dto is null)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new TaxProfileResponse
        {
            BowlerId = dto.BowlerId.Value.ToString(),
            HasSoftwareRecord = dto.HasSoftwareRecord,
            FirstName = dto.Name.FirstName,
            LastName = dto.Name.LastName,
            MiddleName = dto.Name.MiddleName,
            Nickname = dto.Name.Nickname,
            Suffix = dto.Name.Suffix?.Value,
            Status = dto.Status,
            Owner = dto.Owner,
            TriesLeft = dto.TriesLeft,
            CanTryAgainAtUtc = dto.CanTryAgainAtUtc,
            LastErrorCode = dto.LastErrorCode,
            Differences = dto.Differences,
            Verification = dto.Verification is { } verification
                ? new TaxVerificationResponse
                {
                    AtUtc = verification.AtUtc,
                    ByName = verification.ByName,
                    Reason = verification.Reason
                }
                : null,
            History = [.. dto.History.Select(entry => new TaxHistoryResponse
            {
                Action = entry.Action,
                Reason = entry.Reason,
                ByName = entry.ByName,
                AtUtc = entry.AtUtc
            })],
            Version = dto.Version
        }, ct);
    }
}