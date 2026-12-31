using System.Net;

using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.Documents;
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.OilPatterns;
using Neba.TestFactory.Tournaments;
using Neba.Website.Server.Account.Session;
using Neba.Website.Server.Services;

using Refit;

namespace Neba.Website.Tests.Services;

[UnitTest]
[Component("Website.Services")]
public sealed class ApiServicesConfigurationTests
{
    private static IConfiguration BuildConfiguration(string? baseUrl)
    {
        var data = new Dictionary<string, string?>();
        if (baseUrl is not null)
            data["NebaApi:BaseUrl"] = baseUrl;

        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    [Fact(DisplayName = "AddApiServices should register ApiExecutor as scoped and BearerTokenHandler as transient")]
    public void AddApiServices_ShouldRegisterApiExecutorAndBearerTokenHandler()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = BuildConfiguration("https://api.example.com");

        // Act
        services.AddApiServices(configuration);

        // Assert
        services.ShouldContain(sd => sd.ServiceType == typeof(ApiExecutor) && sd.Lifetime == ServiceLifetime.Scoped);
        services.ShouldContain(sd => sd.ServiceType == typeof(BearerTokenHandler) && sd.Lifetime == ServiceLifetime.Transient);
    }

    [Fact(DisplayName = "AddApiServices should register the circuit token services with lifetimes that keep tokens per circuit")]
    public void AddApiServices_ShouldRegisterCircuitTokenServices()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = BuildConfiguration("https://api.example.com");

        // Act
        services.AddApiServices(configuration);

        // Assert
        services.ShouldContain(sd => sd.ServiceType == typeof(SessionTokenCache) && sd.Lifetime == ServiceLifetime.Scoped);
        services.ShouldContain(sd => sd.ServiceType == typeof(CircuitServicesAccessor) && sd.Lifetime == ServiceLifetime.Singleton);
        services.ShouldContain(sd => sd.ServiceType == typeof(CircuitHandler) && sd.ImplementationType == typeof(CircuitServicesActivityHandler) && sd.Lifetime == ServiceLifetime.Scoped);
        services.ShouldContain(sd => sd.ServiceType == typeof(ISessionCookieSync) && sd.ImplementationType == typeof(SessionCookieSync) && sd.Lifetime == ServiceLifetime.Scoped);
        services.ShouldContain(sd => sd.ServiceType == typeof(SessionTokenProtector) && sd.Lifetime == ServiceLifetime.Singleton);
        services.ShouldContain(sd => sd.ServiceType == typeof(TimeProvider) && sd.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact(DisplayName = "AddApiServices should resolve each Refit endpoint with the configured BaseUrl applied")]
    public void AddApiServices_ShouldResolveRefitEndpoints()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        var configuration = BuildConfiguration("https://api.example.com");
        services.AddApiServices(configuration);
        var provider = services.BuildServiceProvider();

        // Act
        var documentsApi = provider.GetRequiredService<IDocumentsApi>();
        var securityApi = provider.GetRequiredService<ISecurityApi>();
        var bowlersApi = provider.GetRequiredService<IBowlersApi>();
        var centersApi = provider.GetRequiredService<IBowlingCentersApi>();
        var lookupsApi = provider.GetRequiredService<IAddressLookupsApi>();
        var taxReportingApi = provider.GetRequiredService<ITaxReportingApi>();
        var finesApi = provider.GetRequiredService<IFinesApi>();

        // Assert
        documentsApi.ShouldNotBeNull();
        securityApi.ShouldNotBeNull();
        bowlersApi.ShouldNotBeNull();
        centersApi.ShouldNotBeNull();
        lookupsApi.ShouldNotBeNull();
        taxReportingApi.ShouldNotBeNull();
        finesApi.ShouldNotBeNull();
    }

    [Fact(DisplayName = "AddApiServices should throw on start validation when BaseUrl is missing")]
    public void AddApiServices_ShouldThrowOnValidation_WhenBaseUrlIsMissing()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = BuildConfiguration(baseUrl: null);
        services.AddApiServices(configuration);
        var provider = services.BuildServiceProvider();

        // Act
        NebaApiConfiguration Act() => provider.GetRequiredService<IOptions<NebaApiConfiguration>>().Value;

        // Assert
        Should.Throw<OptionsValidationException>((Func<NebaApiConfiguration>)Act)
            .Message.ShouldContain("BaseUrl must be a valid absolute URI");
    }

    [Fact(DisplayName = "AddApiServices should throw on start validation when BaseUrl is not absolute")]
    public void AddApiServices_ShouldThrowOnValidation_WhenBaseUrlIsRelative()
    {
        // Arrange
        var services = new ServiceCollection();
        var configuration = BuildConfiguration("/relative-path");
        services.AddApiServices(configuration);
        var provider = services.BuildServiceProvider();

        // Act
        NebaApiConfiguration Act() => provider.GetRequiredService<IOptions<NebaApiConfiguration>>().Value;

        // Assert
        Should.Throw<OptionsValidationException>((Func<NebaApiConfiguration>)Act)
            .Message.ShouldContain("BaseUrl must be a valid absolute URI");
    }

    [Fact(DisplayName = "Should strip Authorization header when redacting an ApiException")]
    public async Task ExceptionRedactor_ShouldStripAuthorizationHeader_WhenApplied()
    {
        // Arrange
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");
        requestMessage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "secret-token");

        using var responseMessage = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Error")
        };

        var apiException = await ApiException.Create(
            requestMessage,
            HttpMethod.Get,
            responseMessage,
            ApiServicesConfiguration.RefitSettings
        );

        // Act
        ApiServicesConfiguration.RefitSettings.ExceptionRedactor!.Invoke(apiException);

        // Assert
        apiException.RequestMessage.Headers.Authorization.ShouldBeNull();
    }

    [Fact(DisplayName = "Should strip Set-Cookie response header when redacting an ApiException")]
    public async Task ExceptionRedactor_ShouldStripSetCookieHeader_WhenApplied()
    {
        // Arrange
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");

        using var responseMessage = new HttpResponseMessage(HttpStatusCode.InternalServerError)
        {
            Content = new StringContent("Error")
        };
        responseMessage.Headers.Add("Set-Cookie", "session=abc123; HttpOnly");

        var apiException = await ApiException.Create(
            requestMessage,
            HttpMethod.Get,
            responseMessage,
            ApiServicesConfiguration.RefitSettings
        );

        // Act
        ApiServicesConfiguration.RefitSettings.ExceptionRedactor!.Invoke(apiException);

        // Assert
        apiException.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    [Fact(DisplayName = "Should cap captured exception content length")]
    public void MaxExceptionContentLength_ShouldBeBounded()
    {
        // Assert
        ApiServicesConfiguration.RefitSettings.MaxExceptionContentLength.ShouldBe(2048);
    }

    [Fact(DisplayName = "Should strip Authorization header when redacting a transport error")]
    public void ExceptionRedactor_ShouldStripAuthorizationHeader_WhenRequestFailsBeforeResponse()
    {
        // Arrange
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com/data");
        requestMessage.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "secret-token");

        var exception = new ApiRequestException(
            requestMessage,
            HttpMethod.Get,
            ApiServicesConfiguration.RefitSettings,
            new HttpRequestException("connection refused"));

        // Act
        ApiServicesConfiguration.RefitSettings.ExceptionRedactor!.Invoke(exception);

        // Assert
        exception.RequestMessage.Headers.Authorization.ShouldBeNull();
    }

    private static async Task<ApiException> RedactAsync(string path, HttpStatusCode status, string mediaType)
    {
        using var requestMessage = new HttpRequestMessage(HttpMethod.Get, "https://api.example.com" + path);
        using var responseMessage = new HttpResponseMessage(status)
        {
            Content = new StringContent("""{"detail":"body"}""", System.Text.Encoding.UTF8, mediaType)
        };

        var exception = await ApiException.Create(requestMessage, HttpMethod.Get, responseMessage, ApiServicesConfiguration.RefitSettings);
        ApiServicesConfiguration.RefitSettings.ExceptionRedactor!.Invoke(exception);

        return exception;
    }

    [Theory(DisplayName = "A failed response from an address, security or tax path should lose its body")]
    [InlineData("/bowlers?name=pell", TestDisplayName = "Bowler search")]
    [InlineData("/bowlers/addresses", TestDisplayName = "Bowler address list")]
    [InlineData("/bowlers/01JSTX1234567890ABCDEFGHJK/address", TestDisplayName = "Bowler address")]
    [InlineData("/address-lookups", TestDisplayName = "Lookup")]
    [InlineData("/bowling-centers/records", TestDisplayName = "Center records")]
    [InlineData("/bowling-centers/records/12345", TestDisplayName = "Center record")]
    [InlineData("/bowling-centers/12345/address", TestDisplayName = "Center address")]
    [InlineData("/security/login", TestDisplayName = "Login")]
    [InlineData("/security/login/two-factor", TestDisplayName = "Code step")]
    [InlineData("/security/me/two-factor", TestDisplayName = "Own two-factor")]
    [InlineData("/security/me/two-factor/authenticator-key", TestDisplayName = "Authenticator key")]
    [InlineData("/security/me/two-factor/recovery-codes", TestDisplayName = "Recovery codes")]
    [InlineData("/security/refresh", TestDisplayName = "Refresh")]
    [InlineData("/tax-years", TestDisplayName = "Tax years")]
    [InlineData("/tax-years/2026", TestDisplayName = "Tax year")]
    [InlineData("/tax-years/2026/earnings", TestDisplayName = "Yearly earnings")]
    [InlineData("/tax-years/2026/earnings/counts", TestDisplayName = "Yearly earnings counts")]
    [InlineData("/tax-years/2026/earnings/01JSTX1234567890ABCDEFGHJK", TestDisplayName = "A bowler's earnings")]
    [InlineData("/tax-years/2026/readiness", TestDisplayName = "Readiness")]
    [InlineData("/fines?year=2027", TestDisplayName = "A year's fines")]
    [InlineData("/fines/01JSTX1234567890ABCDEFGHJK/payment", TestDisplayName = "A fine")]
    [InlineData("/tournaments/01JSTX1234567890ABCDEFGHJK/fines", TestDisplayName = "A tournament's fines")]
    [InlineData("/tournaments/01JSTX1234567890ABCDEFGHJK/outstanding-fines", TestDisplayName = "Outstanding fines")]
    [InlineData("/tournaments/01JSTX1234567890ABCDEFGHJK/registered-bowlers", TestDisplayName = "Registered bowlers")]
    [InlineData("/tournaments/01JSTX1234567890ABCDEFGHJK/squads/01JSTX1234567890ABCDEFGHJK/registrations", TestDisplayName = "A squad's registrations")]
    [InlineData("/tournaments/01JSTX1234567890ABCDEFGHJK/prize-list", TestDisplayName = "A prize list")]
    [InlineData("/tournaments/01JSTX1234567890ABCDEFGHJK/prize-list/saved-copies", TestDisplayName = "Its copies")]
    public async Task ExceptionRedactor_ShouldClearBody_ForPrivateDataPaths(string path)
    {
        // Arrange

        // Act
        var serverFailure = await RedactAsync(path, HttpStatusCode.InternalServerError, "application/problem+json");
        var plainRefusal = await RedactAsync(path, HttpStatusCode.BadRequest, "text/plain");

        // Assert
        serverFailure.Content.ShouldBeNull();
        plainRefusal.Content.ShouldBeNull();
    }

    [Theory(DisplayName = "A refusal in problem details, and any other client's response, should keep its body")]
    [InlineData("/security/me/two-factor", HttpStatusCode.Conflict, TestDisplayName = "409 on two-factor")]
    [InlineData("/security/login/two-factor", HttpStatusCode.UnprocessableEntity, TestDisplayName = "422 on the code step")]
    [InlineData("/bowlers/01JSTX1234567890ABCDEFGHJK/address", HttpStatusCode.UnprocessableEntity, TestDisplayName = "422 on a bowler")]
    [InlineData("/bowling-centers/12345/address", HttpStatusCode.Conflict, TestDisplayName = "409 on a center")]
    [InlineData("/documents/bylaws", HttpStatusCode.InternalServerError, TestDisplayName = "Documents")]
    [InlineData("/bowling-centers", HttpStatusCode.InternalServerError, TestDisplayName = "Public center list")]
    [InlineData("/tournaments/01JSTX1234567890ABCDEFGHJK/squads", HttpStatusCode.InternalServerError, TestDisplayName = "Squads")]
    [InlineData("/fine-templates", HttpStatusCode.InternalServerError, TestDisplayName = "The list of fines")]
    public async Task ExceptionRedactor_ShouldKeepBody(string path, HttpStatusCode status)
    {
        // Arrange

        // Act
        var exception = await RedactAsync(path, status, "application/problem+json");

        // Assert
        exception.Content.ShouldNotBeNull().ShouldContain("body");
    }

    [Fact(DisplayName = "A failed fine should be sent once, so no bowler is charged twice")]
    public async Task FinesClient_ShouldSendPostOnce_WhenItFails()
    {
        // Arrange
        using var handler = new StubHttpMessageHandler();
        handler.Respond(HttpStatusCode.ServiceUnavailable)
            .Respond(HttpStatusCode.ServiceUnavailable);
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        services.AddApiServices(BuildConfiguration("https://api.example.com"));
        // Added last, so it wins over the socket handler each client sets for itself.
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var api = scope.ServiceProvider.GetRequiredService<IFinesApi>();

        // Act
        using var response = await api.GiveFineAsync(
            GiveFineRequestFactory.ValidId, GiveFineRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        handler.Requests.Count.ShouldBe(1);
    }

    [Fact(DisplayName = "A failed oil pattern add should be sent once")]
    public async Task OilPatternsClient_ShouldSendPostOnce_WhenItFails()
    {
        // Arrange
        using var handler = new StubHttpMessageHandler();
        handler.Respond(HttpStatusCode.ServiceUnavailable)
            .Respond(HttpStatusCode.ServiceUnavailable);
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        services.AddApiServices(BuildConfiguration("https://api.example.com"));
        // Added last, so it wins over the socket handler each client sets for itself.
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var api = scope.ServiceProvider.GetRequiredService<IOilPatternsApi>();

        // Act
        using var response = await api.CreateOilPatternAsync(
            CreateOilPatternRequestFactory.Create(), TestContext.Current.CancellationToken);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A failed artifact add should be sent once, so no file is saved twice")]
    public async Task ArtifactsClient_ShouldSendPostOnce_WhenItFails()
    {
        // Arrange
        using var handler = new StubHttpMessageHandler();
        handler.Respond(HttpStatusCode.ServiceUnavailable)
            .Respond(HttpStatusCode.ServiceUnavailable);
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        services.AddApiServices(BuildConfiguration("https://api.example.com"));
        // Added last, so it wins over the socket handler each client sets for itself.
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var api = scope.ServiceProvider.GetRequiredService<ITournamentArtifactsApi>();

        // Act
        using var response = await api.AddTournamentArtifactAsync(
            TournamentArtifactIds.ValidTournamentId, AddTournamentArtifactRequestFactory.Create(),
            TestContext.Current.CancellationToken);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Fact(DisplayName = "A save of a finals report that fails should not be sent again")]
    public async Task TournamentReportsApi_ShouldNotResendASave()
    {
        // Arrange
        using var handler = new StubHttpMessageHandler();
        handler.Respond(HttpStatusCode.ServiceUnavailable)
            .Respond(HttpStatusCode.ServiceUnavailable);
        var services = new ServiceCollection();
        services.AddHttpContextAccessor();
        services.AddLogging();
        services.AddApiServices(BuildConfiguration("https://api.example.com"));
        // Added last, so it wins over the socket handler each client sets for itself.
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var api = scope.ServiceProvider.GetRequiredService<ITournamentReportsApi>();

        // Act
        using var response = await api.SaveFinalsReportAsync(
            TournamentArtifactIds.ValidTournamentId, "cut-sheet", TestContext.Current.CancellationToken);

        // Assert
        response.IsSuccessStatusCode.ShouldBeFalse();
        handler.Requests.ShouldHaveSingleItem();
    }
}