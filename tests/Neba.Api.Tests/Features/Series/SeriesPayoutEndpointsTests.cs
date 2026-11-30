using System.Net;
using System.Net.Http.Json;

using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Series.EditPrizeFund;
using Neba.Api.Contracts.Series.GetPrizeFund;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Series;

using SecurityRoles = Neba.Api.Security.Domain.Roles;
using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Tests.Features.Series;

/// <summary>The payout and Finale endpoints through a real host with the real handlers and JWT pipeline.</summary>
[IntegrationTest]
[Component("Series")]
[Collection<AppDbContextFixture>]
public sealed class SeriesPayoutEndpointsTests(AppDbContextFixture fixture, SecurityDbContextFixture securityFixture)
    : IClassFixture<AppDbContextFixture>, IClassFixture<SecurityDbContextFixture>, IAsyncLifetime
{
    private SeriesApiHost _host = null!;

    public async ValueTask InitializeAsync()
    {
        await fixture.ResetAsync();
        await securityFixture.ResetAsync();
        _host = await SeriesApiHost.StartAsync(fixture, securityFixture);
    }

    public async ValueTask DisposeAsync()
    {
        await _host.DisposeAsync();
        await fixture.ResetAsync();
    }

    // A Tournament Director runs the Finale but does not manage payouts.
    private static string TournamentDirectorToken()
        => TestAccessTokenFactory.Create(
            roles: [SecurityRoles.TournamentDirector],
            permissions: [Permissions.MakeStageOfficial, Permissions.ManageFinale]);

    private async Task<SeriesAggregate> SeedAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        await using var db = fixture.CreateDbContext();
        var season = await SeriesSeed.AddSeasonAsync(db, 2025, ct);

        return await SeriesSeed.AddSeriesAsync(db, season, new DateOnly(2025, 2, 1), ct, name: "Payouts");
    }

    private static string PrizeFundUrl(string seriesId) => $"/series/{seriesId}/prize-fund";

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token, object? body = null)
    {
        using var request = SeriesApiHost.Request(method, url, token, body);

        return await _host.Client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static EditPrizeFundRequest Fund(string id, int version, params SeriesPrizeInput[] amounts)
        => EditPrizeFundRequestFactory.Create(id, EditPrizeFundInputFactory.Create(version, amounts));

    [Theory(DisplayName = "The prize fund endpoints should return 401 without a token and 403 without Series.ManagePayouts")]
    [InlineData("GET", false, HttpStatusCode.Unauthorized, TestDisplayName = "GET anonymous")]
    [InlineData("PUT", false, HttpStatusCode.Unauthorized, TestDisplayName = "PUT anonymous")]
    [InlineData("GET", true, HttpStatusCode.Forbidden, TestDisplayName = "GET as a Tournament Director")]
    [InlineData("PUT", true, HttpStatusCode.Forbidden, TestDisplayName = "PUT as a Tournament Director")]
    public async Task PrizeFund_ShouldRequireManagePayouts(string method, bool signedIn, HttpStatusCode expected)
    {
        // Arrange
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();
        var token = signedIn ? TournamentDirectorToken() : null;

        // Act
        using var response = await SendAsync(
            new HttpMethod(method), PrizeFundUrl(id), token, method == "PUT" ? Fund(id, series.Version) : null);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    [Fact(DisplayName = "PUT should save the whole prize fund with 204, and GET should return it with the new Version")]
    public async Task PrizeFund_ShouldRoundTrip()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();
        var token = SeriesApiHost.ManagerToken();

        // Act
        using var put = await SendAsync(HttpMethod.Put, PrizeFundUrl(id), token,
            Fund(id, series.Version, SeriesPrizeInputFactory.Create(1, 500m), SeriesPrizeInputFactory.Create(2, 250.50m)));
        using var get = await SendAsync(HttpMethod.Get, PrizeFundUrl(id), token);
        var body = await get.Content.ReadFromJsonAsync<PrizeFundResponse>(ct);

        // Assert
        put.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        get.StatusCode.ShouldBe(HttpStatusCode.OK);
        body!.Version.ShouldBe(series.Version + 1);
        body.Positions.Select(row => (row.Position, row.Amount)).ShouldBe([(1, 500m), (2, 250.50m)]);
    }

    [Fact(DisplayName = "GET and PUT should return 404 for an unknown Series")]
    public async Task PrizeFund_ShouldReturn404_ForUnknownSeries()
    {
        // Arrange
        var id = Ulid.NewUlid().ToString();
        var token = SeriesApiHost.ManagerToken();

        // Act
        using var get = await SendAsync(HttpMethod.Get, PrizeFundUrl(id), token);
        using var put = await SendAsync(HttpMethod.Put, PrizeFundUrl(id), token, Fund(id, 0));

        // Assert
        get.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        put.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Theory(DisplayName = "PUT should return 409 for a stale Version and 400 for a row out of range")]
    [InlineData(5, 1, HttpStatusCode.Conflict, TestDisplayName = "stale Version")]
    [InlineData(0, 0, HttpStatusCode.BadRequest, TestDisplayName = "position zero")]
    public async Task PrizeFund_ShouldRejectBadWrites(int versionOffset, int position, HttpStatusCode expected)
    {
        // Arrange
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();

        // Act
        using var response = await SendAsync(HttpMethod.Put, PrizeFundUrl(id), SeriesApiHost.ManagerToken(),
            Fund(id, series.Version + versionOffset, SeriesPrizeInputFactory.Create(position, 1m)));

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    [Fact(DisplayName = "MakeStageOfficial should return 403 for override amounts from a caller without Series.ManagePayouts")]
    public async Task MakeStageOfficial_ShouldReturn403_ForAmountsWithoutManagePayouts()
    {
        // Arrange
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();
        var stageId = series.Stages.First().Id.Value.ToString();
        var request = MakeStageOfficialRequestFactory.Create(
            id, stageId, MakeStageOfficialInputFactory.Create(series.Version, [SeriesPayoutAmountInputFactory.Create()]));

        // Act
        using var response = await SendAsync(
            HttpMethod.Put, $"/series/{id}/stages/{stageId}/official", TournamentDirectorToken(), request);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "PUT payouts should return 401 anonymous, 403 without Series.ManagePayouts and 409 for a position with no payout")]
    [InlineData("anonymous", HttpStatusCode.Unauthorized, TestDisplayName = "caller anonymous, expected Unauthorized")]
    [InlineData("director", HttpStatusCode.Forbidden, TestDisplayName = "caller director, expected Forbidden")]
    [InlineData("manager", HttpStatusCode.Conflict, TestDisplayName = "caller manager, expected Conflict")]
    public async Task EditPayouts_ShouldEnforceAccessAndState(string caller, HttpStatusCode expected)
    {
        // Arrange
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();
        var token = caller switch
        {
            "director" => TournamentDirectorToken(),
            "manager" => SeriesApiHost.ManagerToken(),
            _ => null,
        };
        var request = EditPayoutsRequestFactory.Create(id, EditPayoutsInputFactory.Create(series.Version));

        // Act
        using var response = await SendAsync(HttpMethod.Put, $"/series/{id}/payouts", token, request);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    [Theory(DisplayName = "ReplaceFinalist should return 401 anonymous, 403 without the permission and 409 for the Series' state")]
    [InlineData("anonymous", HttpStatusCode.Unauthorized, TestDisplayName = "caller anonymous, expected Unauthorized")]
    [InlineData("member", HttpStatusCode.Forbidden, TestDisplayName = "caller member, expected Forbidden")]
    [InlineData("manager", HttpStatusCode.Conflict, TestDisplayName = "caller manager, expected Conflict")]
    public async Task ReplaceFinalist_ShouldEnforceAccessAndState(string caller, HttpStatusCode expected)
    {
        // Arrange
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();
        var token = caller switch
        {
            "member" => SeriesApiHost.MemberToken(),
            "manager" => SeriesApiHost.ManagerToken(),
            _ => null,
        };
        var request = ReplaceFinalistRequestFactory.Create(id, ReplaceFinalistInputFactory.Create(series.Version));

        // Act
        using var response = await SendAsync(HttpMethod.Post, $"/series/{id}/finale/replacements", token, request);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    [Theory(DisplayName = "SetFinaleOrder should return 401 anonymous, 403 without the permission and 409 for the Series' state")]
    [InlineData("anonymous", HttpStatusCode.Unauthorized, TestDisplayName = "caller anonymous, expected Unauthorized")]
    [InlineData("member", HttpStatusCode.Forbidden, TestDisplayName = "caller member, expected Forbidden")]
    [InlineData("manager", HttpStatusCode.Conflict, TestDisplayName = "caller manager, expected Conflict")]
    public async Task SetFinaleOrder_ShouldEnforceAccessAndState(string caller, HttpStatusCode expected)
    {
        // Arrange
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();
        var token = caller switch
        {
            "member" => SeriesApiHost.MemberToken(),
            "manager" => SeriesApiHost.ManagerToken(),
            _ => null,
        };
        var request = SetFinaleOrderRequestFactory.Create(id, SetFinaleOrderInputFactory.Create(series.Version));

        // Act
        using var response = await SendAsync(HttpMethod.Put, $"/series/{id}/finale/finishing-order", token, request);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }

    [Theory(DisplayName = "MakeFinaleOfficial should return 401 anonymous, 403 without the permission and 409 for the Series' state")]
    [InlineData("anonymous", HttpStatusCode.Unauthorized, TestDisplayName = "caller anonymous, expected Unauthorized")]
    [InlineData("member", HttpStatusCode.Forbidden, TestDisplayName = "caller member, expected Forbidden")]
    [InlineData("manager", HttpStatusCode.Conflict, TestDisplayName = "caller manager, expected Conflict")]
    public async Task MakeFinaleOfficial_ShouldEnforceAccessAndState(string caller, HttpStatusCode expected)
    {
        // Arrange
        var series = await SeedAsync();
        var id = series.Id.Value.ToString();
        var token = caller switch
        {
            "member" => SeriesApiHost.MemberToken(),
            "manager" => SeriesApiHost.ManagerToken(),
            _ => null,
        };
        var request = MakeFinaleOfficialRequestFactory.Create(id, MakeFinaleOfficialInputFactory.Create(series.Version));

        // Act
        using var response = await SendAsync(HttpMethod.Put, $"/series/{id}/finale/official", token, request);

        // Assert
        response.StatusCode.ShouldBe(expected);
    }
}