using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Bowlers.GetBowlerAddress;

internal sealed class GetBowlerAddressEndpoint(
    IQueryHandler<GetBowlerAddressQuery, ErrorOr<BowlerAddressDto>> queryHandler)
    : Endpoint<GetBowlerAddressRequest, BowlerAddressResponse>
{
    public override void Configure()
    {
        Get("{bowlerId}/address");
        Group<BowlersEndpointGroup>();

        Options(options => options
            .WithVersionSet("Bowlers")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlerAddresses.PolicyName);
        PreProcessor<NoStorePreProcessor<GetBowlerAddressRequest>>();

        Description(description => description
            .WithName("GetBowlerAddress")
            .WithTags("Admin")
            .Produces<BowlerAddressResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetBowlerAddressRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetBowlerAddressQuery { BowlerId = new BowlerId(req.BowlerId) }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new BowlerAddressResponse
        {
            BowlerId = dto.Id.Value.ToString(),
            BowlerName = dto.Name.ToListName(),
            UsbcId = dto.UsbcId,
            Street = dto.Address?.Street,
            Unit = dto.Address?.Unit,
            City = dto.Address?.City,
            Region = dto.Address?.Region,
            Country = dto.Address?.Country,
            PostalCode = dto.Address?.PostalCode,
            Latitude = dto.Address?.Latitude,
            Longitude = dto.Address?.Longitude,
            CannotBeVerified = dto.CannotBeVerified,
            SoftwareSendStatus = dto.SoftwareSendStatus,
            SoftwareSendStatusAt = dto.SoftwareSendStatusAt,
            IsNotSent = dto.IsNotSent,
            CanRetrySend = dto.CanRetrySend,
            IsInSoftware = dto.IsInSoftware,
            Version = dto.Version
        }, ct);
    }
}
