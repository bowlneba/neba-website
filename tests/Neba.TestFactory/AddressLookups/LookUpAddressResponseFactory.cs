using Neba.Api.Contracts.AddressLookups.LookUpAddress;

namespace Neba.TestFactory.AddressLookups;

public static class LookUpAddressResponseFactory
{
    public const bool ValidIsAvailable = true;

    public static LookUpAddressResponse Create(
        bool? isAvailable = null,
        string? unit = null,
        IReadOnlyCollection<AddressMatchResponse>? matches = null)
        => new()
        {
            IsAvailable = isAvailable ?? ValidIsAvailable,
            Unit = unit,
            Matches = matches ?? ((isAvailable ?? ValidIsAvailable) ? [AddressMatchResponseFactory.Create()] : [])
        };
}
