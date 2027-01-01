using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

using Neba.Api.Contracts.AddressLookups;
using Neba.Api.Contracts.Awards;
using Neba.Api.Contracts.Bowlers;
using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.Cache;
using Neba.Api.Contracts.Documents;
using Neba.Api.Contracts.Fines;
using Neba.Api.Contracts.HallOfFame;
using Neba.Api.Contracts.Memberships;
using Neba.Api.Contracts.News;
using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.ReferenceData;
using Neba.Api.Contracts.Seasons;
using Neba.Api.Contracts.Security;
using Neba.Api.Contracts.Series;
using Neba.Api.Contracts.Sponsors;
using Neba.Api.Contracts.Stats;
using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Contracts.Tournaments;
using Neba.Api.Contracts.Tournaments.Lineage;
using Neba.Api.Contracts.Tournaments.PrizeList;
using Neba.Api.Contracts.Tournaments.SidePrizeFunds;
using Neba.Api.Contracts.Tournaments.TournamentArtifacts;
using Neba.Api.Contracts.Tournaments.TournamentReports;
using Neba.Website.Server.Account.Session;

using Refit;

namespace Neba.Website.Server.Services;

internal static class ApiServicesConfiguration
{
    internal static readonly RefitSettings RefitSettings = new()
    {
        ContentSerializer = new SystemTextJsonContentSerializer(
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new Cysharp.Serialization.Json.UlidJsonConverter() },
                NumberHandling = JsonNumberHandling.Strict
            }
        ),
        // ApiException/ApiExceptionBase carry the live request (Authorization header) and response
        // (Set-Cookie header, body) — logging/OTel export can serialize these via reflection, so scrub
        // them before the exception propagates to ApiExecutor's logging/telemetry path. Bodies from address
        // and security paths go too, so no address, token or recovery code reaches a log or trace.
        MaxExceptionContentLength = 2048,
        ExceptionRedactor = exception =>
        {
            exception.RequestMessage.Headers.Authorization = null;

            if (exception is ApiException apiException)
            {
                apiException.Headers.Remove("Set-Cookie");

                if (CarriesPrivateData(apiException.RequestMessage.RequestUri) && !IsClientProblem(apiException))
                {
                    ClearBody(apiException);
                }
            }
        }
    };

    // Responses from these paths can hold addresses, tokens, recovery codes, or names beside earnings, fines or payments. The public
    // /bowling-centers list is not one of them.
    private static bool CarriesPrivateData(Uri? uri)
    {
        if (uri is null)
        {
            return false;
        }

        var path = uri.AbsolutePath;

        return path.StartsWith("/security/", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/bowlers", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/bowlers/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/address-lookups", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/bowling-centers/records", StringComparison.OrdinalIgnoreCase)
            || (path.StartsWith("/bowling-centers/", StringComparison.OrdinalIgnoreCase)
                && path.EndsWith("/address", StringComparison.OrdinalIgnoreCase))
            || path.Equals("/tax-years", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/tax-years/", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/fines", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/fines/", StringComparison.OrdinalIgnoreCase)
            || IsTournamentFines(path)
            || IsSquadRegistrations(path)
            || IsPrizeList(path);
    }

    // Names beside fines, notes and waive reasons. IFinesApi writes these addresses, so their case is known.
    private static bool IsTournamentFines(string path)
        => path.Split('/') is ["", "tournaments", _, "fines" or "outstanding-fines" or "registered-bowlers"];

    // Names, and who has not paid.
    private static bool IsSquadRegistrations(string path)
        => path.Split('/') is ["", "tournaments", _, "squads", _, "registrations"];

    // Names beside money and SMART marks.
    private static bool IsPrizeList(string path)
        => path.Split('/') is ["", "tournaments", _, "prize-list", ..];

    // ApiExecutor reads these for the reason of a 422 or 409, and the API's messages never repeat the private value.
    private static bool IsClientProblem(ApiException exception)
        => (int)exception.StatusCode is >= 400 and < 500
            && string.Equals(
                exception.ContentHeaders?.ContentType?.MediaType, "application/problem+json", StringComparison.OrdinalIgnoreCase);

    private static void ClearBody(ApiException exception)
    {
        exception.Content = null;

        // Refit also keeps a parsed copy of a problem details body.
        if (exception is ValidationApiException { Content: { } problem })
        {
            problem.Detail = null;
            problem.Title = null;
            problem.Instance = null;
            problem.Errors.Clear();
            problem.Extensions.Clear();
        }
    }

    // A save or a send that timed out may have succeeded, so only safe methods retry.
    private static void DisableUnsafeRetries(HttpStandardResilienceOptions options)
        => options.Retry.DisableForUnsafeHttpMethods();

    extension(IServiceCollection services)
    {
        public IServiceCollection AddApiServices(IConfiguration configuration)
        {
            // Refit 17 no longer falls back to reflection JSON on its own; RefitSettings uses options with no
            // source-generated context, so register the reflection support once at startup.
            ReflectionSupport.EnsureRegistered();

            services.AddOptions<NebaApiConfiguration>()
                .Bind(configuration.GetSection("NebaApi"))
                .Validate(config => config.BaseUrl?.IsAbsoluteUri ?? false, "BaseUrl must be a valid absolute URI")
                .ValidateOnStart();

            services.AddSingleton(sp => sp.GetRequiredService<IOptions<NebaApiConfiguration>>().Value);
            services.AddScoped<ApiExecutor>();
            services.AddScoped<SessionTokenCache>();
            services.AddSingleton<CircuitServicesAccessor>();
            services.AddScoped<CircuitHandler, CircuitServicesActivityHandler>();
            services.AddSingleton<SessionTokenProtector>();
            services.AddScoped<ISessionCookieSync, SessionCookieSync>();
            services.AddScoped<SessionReplacement>();
            services.TryAddSingleton(TimeProvider.System);
            services.AddTransient<BearerTokenHandler>();
            services.AddTransient<ClientIpForwardingHandler>();
            services.AddMemoryCache();

            services.RegisterApiEndpoint<IDocumentsApi>(resilience: options =>
            {
                // A cold blob cache miss falls through to a live Google Drive fetch (auth + export),
                // which can exceed the global default 10s attempt timeout. Give this client more room.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(35);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
            });
            services.RegisterApiEndpoint<INewsApi>();
            services.RegisterApiEndpoint<IBowlingCentersApi>(resilience: DisableUnsafeRetries);
            services.RegisterApiEndpoint<IHallOfFameApi>();
            // A resent create could add the pattern twice.
            services.RegisterApiEndpoint<IOilPatternsApi>(resilience: DisableUnsafeRetries);
            // The same fine can be given twice, so a resent POST could charge a bowler twice.
            services.RegisterApiEndpoint<IFinesApi>(resilience: DisableUnsafeRetries);
            services.RegisterApiEndpoint<IAwardsApi>();
            services.RegisterApiEndpoint<IReferenceDataApi>();
            services.RegisterApiEndpoint<ISeasonsApi>();
            services.RegisterApiEndpoint<ISponsorsApi>();
            services.RegisterApiEndpoint<IStatsApi>();
            services.RegisterApiEndpoint<ITournamentsApi>();
            services.RegisterApiEndpoint<ITournamentArtifactsApi>(resilience: options =>
            {
                // Files up to 25 MB go through this client.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(100);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(110);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(200);
                // A resent add could save the same uploaded file twice.
                DisableUnsafeRetries(options);
            });
            services.RegisterApiEndpoint<ITournamentReportsApi>(resilience: options =>
            {
                // Saving a copy makes a PDF and uploads it before it answers, and may wait on another save.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(70);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
                // A save that timed out may still be running.
                DisableUnsafeRetries(options);
            });
            services.RegisterApiEndpoint<IPrizeListApi>(resilience: options =>
            {
                // Making the list builds and uploads two PDFs, and may wait on another save.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(70);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
                // A save or a make that timed out may still be running.
                DisableUnsafeRetries(options);
            });
            services.RegisterApiEndpoint<ISidePrizeFundsApi>(resilience: options =>
                // A create that timed out may still be running.
                DisableUnsafeRetries(options));
            services.RegisterApiEndpoint<ILineageApi>(resilience: options =>
            {
                // Making it official builds and uploads a PDF, and may wait on another save.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(70);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(120);
                DisableUnsafeRetries(options);
            });
            services.RegisterApiEndpoint<IBowlersApi>(resilience: DisableUnsafeRetries);
            services.RegisterApiEndpoint<IAddressLookupsApi>(resilience: options =>
            {
                // The API gives the map service about 10 seconds, so wait longer than that.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(15);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(20);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(40);
                DisableUnsafeRetries(options);
            });
            services.RegisterApiEndpoint<IMembershipsApi>();
            services.RegisterApiEndpoint<ISeriesApi>();
            services.RegisterApiEndpoint<ITaxReportingApi>(resilience: options =>
            {
                // A TIN check hands the request to TaxBandits before it answers.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(45);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(50);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(90);
                // A resend of a TIN check can spend a second try.
                DisableUnsafeRetries(options);
            });
            services.RegisterApiEndpoint<ISecurityApi>(resilience: options =>
            {
                // Turning two-factor sign-in on or off and making new codes call Key Vault and send email before they
                // answer. Giving up too early would lose recovery codes that are shown only once.
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);
                options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(35);
                // Circuit breaker sampling duration must be at least double the attempt timeout.
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
                // A resend can count a wrong code twice, spend a challenge, or lose those codes.
                DisableUnsafeRetries(options);
            });
            services.RegisterApiEndpoint<ICacheApi>();

            return services;
        }

        private void RegisterApiEndpoint<TApi>(Action<HttpStandardResilienceOptions>? resilience = null)
            where TApi : class
        {
            var builder = services
                .AddRefitGeneratedClient<TApi>(RefitSettings)
                .ConfigureHttpClient((sp, client) =>
                {
                    var apiConfig = sp.GetRequiredService<NebaApiConfiguration>();
                    client.BaseAddress = apiConfig.BaseUrl;
                })
                .AddHttpMessageHandler<ClientIpForwardingHandler>()
                .AddHttpMessageHandler<BearerTokenHandler>();

            // The API compresses anonymous reads. Without this the client does not ask for it.
            builder.UseSocketsHttpHandler((handler, _) => handler.AutomaticDecompression = DecompressionMethods.All);

            if (resilience is not null)
            {
                // AddServiceDefaults already gave this client the standard handler. A second one stacks on it and the
                // outer one keeps its own timeouts and retries, so replace it. The API is marked experimental.
#pragma warning disable EXTEXP0001
                builder.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
                builder.AddStandardResilienceHandler(resilience);
            }
        }
    }
}