using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Encryption;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.TaxBandits;
using Neba.TestFactory.Encryption;
using Neba.TestFactory.TaxBandits;

namespace Neba.Api.Tests.TaxBandits;

/// <summary>
/// The adapter as the API wires it, pointed at a <see cref="TaxBanditsServer"/>.
/// </summary>
internal sealed class TaxBanditsHarness : IAsyncDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly WebApplication _app;
    private readonly AsyncServiceScope _scope;

    public TaxBanditsHarness(TaxBanditsServer server, DelegatingHandler? apiHandler = null, TaxBanditsHosts? hosts = null,
        TaxBanditsSettings? settings = null, DelegatingHandler? filingHandler = null)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Configuration.Sources.Clear();
        settings ??= TaxBanditsSettingsFactory.Create();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["TaxBandits:ClientId"] = settings.ClientId,
            ["TaxBandits:ClientSecret"] = settings.ClientSecret,
            ["TaxBandits:UserToken"] = settings.UserToken,
            ["TaxBandits:ReferenceId"] = settings.ReferenceId,
            ["TaxBandits:Environment"] = settings.Environment,
            ["TaxBandits:PayerBusinessId"] = settings.PayerBusinessId,
            ["TaxBandits:PayerContactFirstName"] = settings.PayerContactFirstName,
            ["TaxBandits:PayerContactLastName"] = settings.PayerContactLastName,
            ["TaxBandits:PayerContactPhone"] = settings.PayerContactPhone,
            ["TaxBandits:PayerContactEmail"] = settings.PayerContactEmail,
            ["TaxBandits:TinPublicKey"] = settings.TinPublicKey,
        });
        builder.Logging.ClearProviders().SetMinimumLevel(LogLevel.Trace).AddFakeLogging();

        // As ServiceDefaults does, so the tests show TaxBandits' clients drop it.
        builder.Services.ConfigureHttpClientDefaults(client => client.AddStandardResilienceHandler());
        builder.AddTaxBandits();
        builder.Services.AddSingleton(hosts ?? server.Hosts); // the last registration wins
        builder.Services.AddSingleton<TimeProvider>(Clock).AddTestBowlerPii();

        if (apiHandler is not null)
        {
            builder.Services.AddHttpClient(TaxBanditsConfiguration.ApiClient).AddHttpMessageHandler(() => apiHandler);
        }

        if (filingHandler is not null)
        {
            builder.Services.AddHttpClient(TaxBanditsConfiguration.FilingClient).AddHttpMessageHandler(() => filingHandler);
        }

        _app = builder.Build();
        _scope = _app.Services.CreateAsyncScope();
    }

    public FakeTimeProvider Clock { get; } = new(Now);

    public ITinMatcher Matcher => _scope.ServiceProvider.GetRequiredService<ITinMatcher>();

    public IInformationReturnFiler Filer => _scope.ServiceProvider.GetRequiredService<IInformationReturnFiler>();

    public TaxBanditsTokenProvider Tokens => _app.Services.GetRequiredService<TaxBanditsTokenProvider>();

    public IHttpClientFactory Clients => _app.Services.GetRequiredService<IHttpClientFactory>();

    public FakeLogCollector Logs => _app.Services.GetFakeLogCollector();

    public Task<Encrypted<BowlerPii>> SealAsync(string digits, CancellationToken ct)
        => _scope.ServiceProvider.GetRequiredService<IEncryptor<BowlerPii>>().EncryptAsync(digits, ct);

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _app.DisposeAsync();
    }
}