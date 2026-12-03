namespace Neba.Api.Features.AddressLookups.LookUpAddress;

internal sealed record AddressLookupDto
{
    public required IReadOnlyCollection<AddressLookupMatchDto> Matches { get; init; }
}
