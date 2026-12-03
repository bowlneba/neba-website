using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.GetBowlerAddressCounts;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Contracts.Bowlers.SaveBowlerAddress;
using Neba.Api.Contracts.Security;
using Neba.TestFactory;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.ReferenceData;
using Neba.Website.Server.Management.Bowlers.Addresses;
using Neba.Website.Server.Time;

using Refit;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

internal sealed class BowlerAddressesHost : AddressPageHost
{
    public BowlerAddressesHost()
    {
        TimeZone.Setup(x => x.ToLocalAsync(It.IsAny<DateTimeOffset>())).ReturnsAsync((DateTimeOffset utc) => utc);
        Ctx.Services.AddSingleton(Api.Object);
        Ctx.Services.AddSingleton(TimeZone.Object);

        ReferenceData.Setup(x => x.GetCanadianProvincesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(CanadianProvinceResponseFactory.CreateAll().ToList());
        SetupCounts(BowlerAddressCountsResponseFactory.Create());
    }

    public Mock<IBowlersApi> Api { get; } = new(MockBehavior.Strict);

    public Mock<IClientTimeZoneService> TimeZone { get; } = new(MockBehavior.Strict);

    public List<(string? Filter, string? Search, int Page, CancellationToken Token)> ListCalls { get; } = [];

    public void SignInAsViewer() => SignIn(Permissions.ViewBowlerAddresses.PolicyName);

    public void SignInAsVerifier()
        => SignIn(Permissions.ViewBowlerAddresses.PolicyName, Permissions.VerifyBowlerAddresses.PolicyName);

    public void SetupCounts(BowlerAddressCountsResponse counts) => SetupCounts(Responses.Ok(counts));

    public void SetupCounts(IApiResponse<BowlerAddressCountsResponse> response)
        => Api.Setup(x => x.GetBowlerAddressCountsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(response);

    public void SetupLists(
        Func<string?, string?, int, Task<IApiResponse<PaginationResponse<BowlerAddressListItemResponse>>>> respond)
        => Api.Setup(x => x.ListBowlerAddressesAsync(
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int>(), 25, It.IsAny<CancellationToken>()))
            .Returns((string? filter, string? search, int page, int _, CancellationToken token) =>
            {
                ListCalls.Add((filter, search, page, token));
                return respond(filter, search, page);
            });

    /// <summary>Every list call returns these rows as one page.</summary>
    public void SetupRows(params BowlerAddressListItemResponse[] rows)
    {
        var response = Responses.Ok(PaginationResponseFactory.Create<BowlerAddressListItemResponse>(rows));
        SetupLists((_, _, _) => Task.FromResult(response));
    }

    public void SetupBowler(BowlerAddressResponse bowler) => SetupBowler(bowler.BowlerId, Responses.Ok(bowler));

    /// <summary>The loads of <paramref name="bowlerId"/> return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupBowler(string bowlerId, params IApiResponse<BowlerAddressResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<BowlerAddressResponse>>(responses);
        Api.Setup(x => x.GetBowlerAddressAsync(bowlerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public void SetupBowlerPending(string bowlerId, TaskCompletionSource<IApiResponse<BowlerAddressResponse>> completion)
        => Api.Setup(x => x.GetBowlerAddressAsync(bowlerId, It.IsAny<CancellationToken>())).Returns(completion.Task);

    public List<SaveBowlerAddressRequest> SetupSave(string bowlerId, Func<Task<IApiResponse>> respond)
    {
        var requests = new List<SaveBowlerAddressRequest>();
        Api.Setup(x => x.SaveBowlerAddressAsync(bowlerId, It.IsAny<SaveBowlerAddressRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, SaveBowlerAddressRequest request, CancellationToken _) =>
            {
                requests.Add(request);
                return respond();
            });
        return requests;
    }

    public List<SaveBowlerAddressRequest> SetupSave(string bowlerId, IApiResponse response)
        => SetupSave(bowlerId, () => Task.FromResult(response));

    public void SetupResend(string bowlerId, IApiResponse response)
        => Api.Setup(x => x.ResendBowlerAddressAsync(bowlerId, It.IsAny<CancellationToken>())).ReturnsAsync(response);

    /// <summary>Renders at the page's address with <paramref name="query"/>, such as "?filter=all&amp;bowler=x".</summary>
    public IRenderedComponent<BowlerAddresses> Render(string query = "")
    {
        Navigation.NavigateTo(BowlerAddressesModule.Route + query);

        return Ctx.Render<BowlerAddresses>(p => p.Add(x => x.SearchDebounceMilliseconds, 0));
    }
}
