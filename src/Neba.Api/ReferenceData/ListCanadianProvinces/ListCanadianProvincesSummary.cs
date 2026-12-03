using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts;
using Neba.Api.Contracts.ReferenceData;

namespace Neba.Api.ReferenceData.ListCanadianProvinces;

internal sealed class ListCanadianProvincesSummary
    : Summary<ListCanadianProvincesEndpoint>
{
    public ListCanadianProvincesSummary()
    {
        Summary = "Lists all Canadian provinces.";
        Description = "Retrieves the full list of Canadian provinces and territories, for populating province dropdowns.";

        Response(200, "The list of Canadian provinces and territories.",
            contentType: MediaTypeNames.Application.Json,
            example: new CollectionResponse<CanadianProvinceResponse>
            {
                Items =
                [
                    new CanadianProvinceResponse { Name = "Ontario", Code = "ON" }
                ],
            });
    }
}
