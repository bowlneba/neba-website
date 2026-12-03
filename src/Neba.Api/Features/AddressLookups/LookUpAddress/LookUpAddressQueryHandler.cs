using ErrorOr;

using Neba.Api.Geography;
using Neba.Api.Messaging;

namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed class LookUpAddressQueryHandler(IAddressGeocoder geocoder, IAddressMatchProtector matchProtector)
    : IQueryHandler<LookUpAddressQuery, ErrorOr<AddressLookupDto>>
{
    public async Task<ErrorOr<AddressLookupDto>> HandleAsync(LookUpAddressQuery query, CancellationToken cancellationToken)
    {
        var matches = await geocoder.SearchAsync(
            new AddressSearch
            {
                Street = query.Street,
                City = query.City,
                Region = query.Region,
                PostalCode = query.PostalCode,
                Country = query.Country
            }, cancellationToken);

        if (matches.IsError)
        {
            return matches.Errors;
        }

        return new AddressLookupDto { Matches = [.. matches.Value.Select(ToDto)] };
    }

    private AddressLookupMatchDto ToDto(AddressMatch match)
    {
        var canBeSelected = match.CanBeSelected;

        return new AddressLookupMatchDto
        {
            FormattedAddress = match.FormattedAddress,
            Street = match.Street,
            City = match.City,
            Region = match.Region,
            PostalCode = match.PostalCode,
            Country = match.CountryCode,
            Latitude = match.Coordinates.Latitude,
            Longitude = match.Coordinates.Longitude,
            Confidence = match.Confidence,
            IsPartial = match.IsPartial,
            CanBeSelected = canBeSelected,
            // Only a pickable match gets a token, so save refuses the rest by itself.
            MatchToken = canBeSelected ? matchProtector.Protect(match.ToAddress().Value) : null
        };
    }
}
