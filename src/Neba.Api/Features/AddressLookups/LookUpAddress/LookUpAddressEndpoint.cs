using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contacts.Domain;
using Neba.Api.Contracts.AddressLookups.LookUpAddress;
using Neba.Api.Messaging;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed class LookUpAddressEndpoint(
    IQueryHandler<LookUpAddressQuery, ErrorOr<AddressLookupDto>> queryHandler)
    : Endpoint<LookUpAddressRequest, LookUpAddressResponse>
{
    public override void Configure()
    {
        // POST so the address stays out of the URL.
        Post(string.Empty);
        Group<AddressLookupsEndpointGroup>();

        Options(options => options
            .WithVersionSet("AddressLookups")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.CanLookUpAddressesPolicyName);
        PreProcessor<NoStorePreProcessor<LookUpAddressRequest>>();

        Description(description => description
            .WithName("LookUpAddress")
            .WithTags("Admin")
            .Produces<LookUpAddressResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden));
    }

    public override async Task HandleAsync(LookUpAddressRequest req, CancellationToken ct)
    {
        var result = await queryHandler.HandleAsync(
            new LookUpAddressQuery
            {
                Street = req.Street,
                City = req.City,
                Region = req.Region,
                PostalCode = req.PostalCode,
                Country = Country.FromValue(req.Country)
            }, ct);

        // The only failure is an unavailable service. A 200 keeps clients from retrying it.
        var response = result.IsError
            ? new LookUpAddressResponse { IsAvailable = false, Unit = req.Unit, Matches = [] }
            : new LookUpAddressResponse
            {
                IsAvailable = true,
                Unit = req.Unit,
                Matches = [.. result.Value.Matches.Select(match => new AddressMatchResponse
                {
                    FormattedAddress = match.FormattedAddress,
                    Street = match.Street,
                    City = match.City,
                    Region = match.Region,
                    PostalCode = match.PostalCode,
                    Country = match.Country,
                    Latitude = match.Latitude,
                    Longitude = match.Longitude,
                    Confidence = match.Confidence,
                    IsPartial = match.IsPartial,
                    CanBeSelected = match.CanBeSelected,
                    MatchToken = match.MatchToken
                })]
            };

        // Stryker disable once Statement
        await Send.OkAsync(response, ct);
    }
}
