using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.Contact;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.BowlingCenters.GetBowlingCenterRecord;

internal sealed class GetBowlingCenterRecordEndpoint(
    IQueryHandler<GetBowlingCenterRecordQuery, ErrorOr<BowlingCenterRecordDto>> queryHandler)
    : Endpoint<GetBowlingCenterRecordRequest, BowlingCenterRecordResponse>
{
    public override void Configure()
    {
        Get("records/{certificationNumber}");
        Group<BowlingCentersEndpointGroup>();

        Options(options => options
            .WithVersionSet("BowlingCenters")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.ViewBowlingCenters.PolicyName);
        PreProcessor<NoStorePreProcessor<GetBowlingCenterRecordRequest>>();

        Description(description => description
            .WithName("GetBowlingCenterRecord")
            .WithTags("Admin")
            .Produces<BowlingCenterRecordResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(GetBowlingCenterRecordRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new GetBowlingCenterRecordQuery { CertificationNumber = req.CertificationNumber }, ct);

        if (result.IsError)
        {
            await Send.NotFoundAsync(ct);
            // Stryker disable once Statement
            return;
        }

        var dto = result.Value;

        // Stryker disable once Statement
        await Send.OkAsync(new BowlingCenterRecordResponse
        {
            CertificationNumber = dto.CertificationNumber,
            Name = dto.Name,
            Status = dto.Status,
            Street = dto.Address.Street,
            Unit = dto.Address.Unit,
            City = dto.Address.City,
            Region = dto.Address.Region,
            Country = dto.Address.Country,
            PostalCode = dto.Address.PostalCode,
            // The database requires coordinates on every center.
            Latitude = dto.Address.Latitude!.Value,
            Longitude = dto.Address.Longitude!.Value,
            PhoneNumbers = [.. dto.PhoneNumbers.Select(phone => new PhoneNumberResponse
            {
                PhoneNumberType = phone.PhoneNumberType,
                PhoneNumber = phone.Number
            })],
            EmailAddress = dto.EmailAddress,
            Website = dto.Website,
            LaneRanges = [.. dto.LaneRanges.Select(range => new BowlingCenterRecordLaneRangeResponse
            {
                StartLane = range.StartLane,
                EndLane = range.EndLane,
                PinFallType = range.PinFallType
            })],
            Version = dto.Version
        }, ct);
    }
}
