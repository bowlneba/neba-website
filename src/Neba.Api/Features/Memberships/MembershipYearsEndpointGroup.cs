using Asp.Versioning;

using FastEndpoints;
using FastEndpoints.AspVersioning;

namespace Neba.Api.Features.Memberships;

internal sealed class MembershipYearsEndpointGroup
    : SubGroup<BaseEndpointGroup>
{
    public MembershipYearsEndpointGroup()
    {
        VersionSets.CreateApi("Memberships", v => v
            .HasApiVersion(new ApiVersion(1, 0)));

        Configure("membership-years", endpoint => endpoint
            .Description(description => description
                .WithTags("Memberships")
                .ProducesProblemDetails(500)));
    }
}
