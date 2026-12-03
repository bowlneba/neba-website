using Neba.Api.Contracts.AddressLookups.LookUpAddress;

using Refit;

namespace Neba.Api.Contracts.AddressLookups;

/// <summary>Defines the address lookup API contract.</summary>
public interface IAddressLookupsApi
{
    /// <summary>Looks an address up on the map service. Requires either address verify permission.</summary>
    [Post("/address-lookups")]
    Task<IApiResponse<LookUpAddressResponse>> LookUpAddressAsync(
        LookUpAddressRequest request, CancellationToken cancellationToken = default);
}
