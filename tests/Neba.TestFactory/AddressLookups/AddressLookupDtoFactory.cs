using Neba.Api.Features.AddressLookups.LookUpAddress;

namespace Neba.TestFactory.AddressLookups;

internal static class AddressLookupDtoFactory
{
    public static AddressLookupDto Create(IReadOnlyCollection<AddressLookupMatchDto>? matches = null)
        => new() { Matches = matches ?? [AddressLookupMatchDtoFactory.Create()] };
}
