using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.TaxReporting;

internal sealed class TaxReturnsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public TaxReturnsEndpointGroup()
    {
        VersionSets.CreateApi("TaxReturns", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("tax-returns", endpoint => endpoint
            .Description(description => description
                .WithTags("TaxReporting")
                .ProducesProblemDetails(500)));
    }
}
