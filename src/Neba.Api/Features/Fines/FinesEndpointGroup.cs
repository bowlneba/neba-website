using Asp.Versioning;
using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.Fines;

internal sealed class FinesEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public FinesEndpointGroup()
    {
        VersionSets.CreateApi("Fines", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("fines", endpoint => endpoint
            .Description(description => description
                .WithTags("Fines")
                .ProducesProblemDetails(500)));
    }
}
