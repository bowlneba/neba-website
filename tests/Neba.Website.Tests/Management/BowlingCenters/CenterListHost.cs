using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts;
using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.ListBowlingCenterRecords;
using Neba.Api.Contracts.Security;
using Neba.TestFactory;
using Neba.Website.Server.Management.BowlingCenters;

using Refit;

namespace Neba.Website.Tests.Management.BowlingCenters;

internal sealed class CenterListHost : AddressPageHost
{
    public CenterListHost()
    {
        Ctx.Services.AddSingleton(Api.Object);
        SignIn(Permissions.ViewBowlingCenters.PolicyName);
    }

    public Mock<IBowlingCentersApi> Api { get; } = new(MockBehavior.Strict);

    public List<(string? Search, int Page, CancellationToken Token)> ListCalls { get; } = [];

    public void SetupLists(
        Func<string?, int, Task<IApiResponse<PaginationResponse<BowlingCenterRecordSummaryResponse>>>> respond)
        => Api.Setup(x => x.ListBowlingCenterRecordsAsync(
                It.IsAny<string?>(), It.IsAny<int>(), 25, It.IsAny<CancellationToken>()))
            .Returns((string? search, int page, int _, CancellationToken token) =>
            {
                ListCalls.Add((search, page, token));
                return respond(search, page);
            });

    public void SetupRows(params BowlingCenterRecordSummaryResponse[] rows)
    {
        var response = Responses.Ok(PaginationResponseFactory.Create<BowlingCenterRecordSummaryResponse>(rows));
        SetupLists((_, _) => Task.FromResult(response));
    }

    public IRenderedComponent<BowlingCenterList> Render(string query = "")
    {
        Navigation.NavigateTo(BowlingCentersModule.Route + query);

        return Ctx.Render<BowlingCenterList>(p => p.Add(x => x.SearchDebounceMilliseconds, 0));
    }
}
