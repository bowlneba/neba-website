using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxBandits;

namespace Neba.Api.Tests.TaxBandits;

[IntegrationTest]
[Component("TaxBandits")]
public sealed class TaxBanditsConfigurationTests
{
    // The app is stopped, never disposed (docs/learnings/testing.md).
    private static async Task<Exception?> StartAsync(Dictionary<string, string?> settings)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = "Production" });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(settings);
        builder.WebHost.UseTestServer();
        builder.AddTaxBandits();
        var app = builder.Build();

        var exception = await Record.ExceptionAsync(() => app.StartAsync(TestContext.Current.CancellationToken));
        await app.StopAsync(TestContext.Current.CancellationToken);

        return exception;
    }

    [Fact(DisplayName = "Startup should stop when the TaxBandits settings are blank")]
    public async Task Start_ShouldThrow_WhenSettingsAreBlank()
    {
        // Arrange
        Dictionary<string, string?> settings = [];

        // Act
        var exception = await StartAsync(settings);

        // Assert
        exception.ShouldBeOfType<OptionsValidationException>();
    }

    [Fact(DisplayName = "Startup should succeed when the TaxBandits settings are complete")]
    public async Task Start_ShouldSucceed_WhenSettingsAreComplete()
    {
        // Arrange
        var valid = TaxBanditsSettingsFactory.Create();
        Dictionary<string, string?> settings = new()
        {
            ["TaxBandits:ClientId"] = valid.ClientId,
            ["TaxBandits:ClientSecret"] = valid.ClientSecret,
            ["TaxBandits:UserToken"] = valid.UserToken,
            ["TaxBandits:ReferenceId"] = valid.ReferenceId,
            ["TaxBandits:Environment"] = valid.Environment,
        };

        // Act
        var exception = await StartAsync(settings);

        // Assert
        exception.ShouldBeNull();
    }
}
