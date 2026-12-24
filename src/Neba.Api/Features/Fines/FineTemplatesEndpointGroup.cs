using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.Fines;

internal sealed class FineTemplatesEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public FineTemplatesEndpointGroup()
    {
        VersionSets.CreateApi("FineTemplates", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("fine-templates", endpoint => endpoint
            .Description(description => description
                .WithTags("FineTemplates")
                .ProducesProblemDetails(500)));
    }
}