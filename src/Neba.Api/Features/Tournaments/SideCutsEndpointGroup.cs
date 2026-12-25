using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.Tournaments;

internal sealed class SideCutsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public SideCutsEndpointGroup()
    {
        VersionSets.CreateApi("SideCuts", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("side-cuts", endpoint => endpoint
            .Description(description => description
                .WithTags("SideCuts")
                .ProducesProblemDetails(500)));
    }
}
