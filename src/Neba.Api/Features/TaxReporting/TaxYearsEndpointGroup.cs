using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.TaxReporting;

internal sealed class TaxYearsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public TaxYearsEndpointGroup()
    {
        VersionSets.CreateApi("TaxReporting", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("tax-years", endpoint => endpoint
            .Description(description => description
                .WithTags("TaxReporting")
                .ProducesProblemDetails(500)));
    }
}
