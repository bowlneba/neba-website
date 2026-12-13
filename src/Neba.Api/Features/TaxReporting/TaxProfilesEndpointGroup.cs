using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.TaxReporting;

internal sealed class TaxProfilesEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public TaxProfilesEndpointGroup()
    {
        VersionSets.CreateApi("TaxProfiles", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("tax-profiles", endpoint => endpoint
            .Description(description => description
                .WithTags("TaxReporting")
                .ProducesProblemDetails(500)));
    }
}
