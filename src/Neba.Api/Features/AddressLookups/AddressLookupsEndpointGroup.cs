using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.AddressLookups;

internal sealed class AddressLookupsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public AddressLookupsEndpointGroup()
    {
        VersionSets.CreateApi("AddressLookups", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("address-lookups", endpoint => endpoint
            .Description(description => description
                .WithTags("AddressLookups")
                .ProducesProblemDetails(500)));
    }
}
