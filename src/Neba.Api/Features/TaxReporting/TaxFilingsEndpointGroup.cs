using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.TaxReporting;

internal sealed class TaxFilingsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public TaxFilingsEndpointGroup()
    {
        VersionSets.CreateApi("TaxFilings", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("tax-filings", endpoint => endpoint
            .Description(description => description
                .WithTags("TaxReporting")
                .ProducesProblemDetails(500)));
    }
}
