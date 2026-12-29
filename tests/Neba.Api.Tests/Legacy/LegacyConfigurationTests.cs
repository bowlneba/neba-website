using System.Data;

using FluentValidation;

using Microsoft.AspNetCore.Builder;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

using Neba.Api.Features.Bowlers;
using Neba.Api.Features.Series;
using Neba.Api.Features.Stats.Calculation;
using Neba.Api.Legacy;
using Neba.Api.Legacy.Registrations;
using Neba.Api.Legacy.Tournaments;
using Neba.Api.Legacy.Tournaments.Stats;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy;

[IntegrationTest]
[Component("Legacy")]
public sealed class LegacyConfigurationTests
{
    [Fact(DisplayName = "AddLegacy should register IDbConnection as a scoped SqlConnection")]
    public void AddLegacy_ShouldRegisterIDbConnection_AsScopedSqlConnection()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = Environments.Development });

        // Act
        builder.AddLegacy();

        // Assert
        builder.Services.ShouldContain(sd =>
            sd.ServiceType == typeof(IDbConnection) &&
            sd.Lifetime == ServiceLifetime.Scoped);

        using var serviceProvider = builder.Services.BuildServiceProvider();
        using var scope = serviceProvider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IDbConnection>().ShouldBeOfType<SqlConnection>();
    }

    [Theory(DisplayName = "AddLegacy should register the registration request validators")]
    [InlineData(typeof(IValidator<NewRegistrationRequest>), TestDisplayName = "New")]
    [InlineData(typeof(IValidator<UpdateRegistrationRequest>), TestDisplayName = "Update")]
    [InlineData(typeof(IValidator<DeleteRegistrationRequest>), TestDisplayName = "Delete")]
    public void AddLegacy_ShouldRegisterRegistrationValidators(Type validator)
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();

        // Act
        builder.AddLegacy();

        // Assert
        builder.Services.ShouldContain(sd => sd.ServiceType == validator && sd.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact(DisplayName = "AddLegacy should register the legacy match play source as the Placement Round's source")]
    public void AddLegacy_ShouldRegisterPlacementPlaySource()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();

        // Act
        builder.AddLegacy();

        // Assert
        builder.Services.ShouldContain(sd =>
            sd.ServiceType == typeof(IPlacementPlaySource) &&
            Equals(sd.ServiceKey, "software") &&
            sd.KeyedImplementationType == typeof(LegacyPlacementPlaySource) &&
            sd.Lifetime == ServiceLifetime.Scoped);
    }

    [Theory(DisplayName = "AddLegacy should register the season stats services")]
    [InlineData(typeof(ISoftwareStatsSource), typeof(LegacyStatsSource), TestDisplayName = "Software source")]
    [InlineData(typeof(SeasonStatsComparison), typeof(SeasonStatsComparison), TestDisplayName = "Comparison")]
    public void AddLegacy_ShouldRegisterSeasonStatsServices(Type service, Type implementation)
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();

        // Act
        builder.AddLegacy();

        // Assert
        builder.Services.ShouldContain(sd =>
            sd.ServiceType == service && sd.ImplementationType == implementation && sd.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact(DisplayName = "AddLegacy should register LegacyDecryptor as a singleton")]
    public void AddLegacy_ShouldRegisterLegacyDecryptor_AsSingleton()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();

        // Act
        builder.AddLegacy();

        // Assert
        builder.Services.ShouldContain(sd =>
            sd.ServiceType == typeof(LegacyDecryptor) &&
            sd.Lifetime == ServiceLifetime.Singleton);

        using var serviceProvider = builder.Services.BuildServiceProvider();
        serviceProvider.GetRequiredService<LegacyDecryptor>().ShouldNotBeNull();
    }

    [Fact(DisplayName = "AddLegacy should bind LegacySettings from the Legacy configuration section")]
    public void AddLegacy_ShouldBindLegacySettings_FromConfiguration()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:ApiKey"] = "config-api-key",
            ["Legacy:ConnectionString"] = "data source=test;initial catalog=neba",
            ["Legacy:SsnPassphrase"] = "config-passphrase",
            ["Legacy:WriteUsername"] = "config-writer",
            ["Legacy:WritePassword"] = "config-write-password"
        });

        // Act
        builder.AddLegacy();

        // Assert
        var settings = builder.Services.BuildServiceProvider()
            .GetRequiredService<IOptions<LegacySettings>>().Value;
        settings.ApiKey.ShouldBe("config-api-key");
        settings.ConnectionString.ShouldBe("data source=test;initial catalog=neba");
        settings.SsnPassphrase.ShouldBe("config-passphrase");
        settings.WriteUsername.ShouldBe("config-writer");
        settings.WritePassword.ShouldBe("config-write-password");
    }

    [Fact(DisplayName = "AddLegacy should use empty defaults when the Legacy section is absent")]
    public void AddLegacy_ShouldUseEmptyDefaults_WhenSectionIsAbsent()
    {
        // Arrange: Development, where no Legacy setting is required.
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.Configuration.Sources.Clear();

        // Act
        builder.AddLegacy();

        // Assert
        var settings = builder.Services.BuildServiceProvider()
            .GetRequiredService<IOptions<LegacySettings>>().Value;
        settings.ApiKey.ShouldBe(string.Empty);
        settings.ConnectionString.ShouldBe(string.Empty);
        settings.SsnPassphrase.ShouldBe(string.Empty);
        settings.WriteUsername.ShouldBe(string.Empty);
        settings.WritePassword.ShouldBe(string.Empty);
    }

    [Theory(DisplayName = "Startup should fail outside Development when the legacy passphrase is missing")]
    [InlineData("Production", "", true, TestDisplayName = "Production without it")]
    [InlineData("Staging", " ", true, TestDisplayName = "Staging with a blank one")]
    [InlineData("Production", "a-passphrase", false, TestDisplayName = "Production with it")]
    [InlineData("Development", "", false, TestDisplayName = "Development without it")]
    public async Task AddLegacy_ShouldRequireSsnPassphrase_OutsideDevelopment(string environment, string passphrase, bool fails)
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:SsnPassphrase"] = passphrase,
            // Present in every case, so only the passphrase decides the result.
            ["Legacy:WriteUsername"] = "writer",
            ["Legacy:WritePassword"] = "write-password"
        });
        builder.AddLegacy();
        using var serviceProvider = builder.Services.BuildServiceProvider();

        // Act: the check the host runs at startup.
        var exception = await Record.ExceptionAsync(
            () => serviceProvider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(TestContext.Current.CancellationToken));

        // Assert
        if (fails)
        {
            exception.ShouldBeOfType<OptionsValidationException>().Message.ShouldContain("Legacy:SsnPassphrase");
        }
        else
        {
            exception.ShouldBeNull();
        }
    }

    [Theory(DisplayName = "Startup should fail outside Development when the Software write login is incomplete")]
    [InlineData("Production", "", "write-password", true, TestDisplayName = "Production without a user")]
    [InlineData("Production", "writer", " ", true, TestDisplayName = "Production with a blank password")]
    [InlineData("Staging", "", "", true, TestDisplayName = "Staging without either")]
    [InlineData("Production", "writer", "write-password", false, TestDisplayName = "Production with both")]
    [InlineData("Development", "", "", false, TestDisplayName = "Development without either")]
    public async Task AddLegacy_ShouldRequireWriteLogin_OutsideDevelopment(string environment, string username, string password, bool fails)
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:SsnPassphrase"] = "a-passphrase",
            ["Legacy:WriteUsername"] = username,
            ["Legacy:WritePassword"] = password
        });
        builder.AddLegacy();
        using var serviceProvider = builder.Services.BuildServiceProvider();

        // Act: the check the host runs at startup.
        var exception = await Record.ExceptionAsync(
            () => serviceProvider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(TestContext.Current.CancellationToken));

        // Assert
        if (fails)
        {
            exception.ShouldBeOfType<OptionsValidationException>().Message.ShouldContain("Legacy:WriteUsername");
        }
        else
        {
            exception.ShouldBeNull();
        }
    }

    [Theory(DisplayName = "Startup should fail when the Software write login is the read login")]
    [InlineData("data source=test;user id=reader;password=x", "reader", true, TestDisplayName = "Same name")]
    [InlineData("data source=test;user id=Reader;password=x", "READER", true, TestDisplayName = "Different case")]
    [InlineData("data source=test;user id=reader@server;password=x", "reader", true, TestDisplayName = "Server suffix on the read login")]
    [InlineData("data source=test;user id=reader;password=x", " reader@server ", true, TestDisplayName = "Server suffix on the write login")]
    [InlineData("data source=test;user id=reader;password=x", "writer", false, TestDisplayName = "Another login")]
    [InlineData("data source=test;integrated security=true", "writer", false, TestDisplayName = "No read login named")]
    public async Task AddLegacy_ShouldRequireSeparateWriteLogin(string connectionString, string writeUsername, bool fails)
    {
        // Arrange: Development, so only the comparison can fail.
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.Configuration.Sources.Clear();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:ConnectionString"] = connectionString,
            ["Legacy:WriteUsername"] = writeUsername,
            ["Legacy:WritePassword"] = "write-password"
        });
        builder.AddLegacy();
        using var serviceProvider = builder.Services.BuildServiceProvider();

        // Act
        var exception = await Record.ExceptionAsync(
            () => serviceProvider.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(TestContext.Current.CancellationToken));

        // Assert
        if (fails)
        {
            exception.ShouldBeOfType<OptionsValidationException>().Message.ShouldContain("must not be the read login");
        }
        else
        {
            exception.ShouldBeNull();
        }
    }

    [Fact(DisplayName = "AddLegacy should register the Software write connection factory as a singleton, apart from IDbConnection")]
    public void AddLegacy_ShouldRegisterWriteConnectionFactory_AsSingleton()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder();

        // Act
        builder.AddLegacy();

        // Assert
        builder.Services.ShouldContain(sd =>
            sd.ServiceType == typeof(LegacyWriteConnectionFactory) &&
            sd.Lifetime == ServiceLifetime.Singleton);
        builder.Services.Count(sd => sd.ServiceType == typeof(IDbConnection)).ShouldBe(1);
    }

    [Fact(DisplayName = "AddLegacy should register the Software address write-back, off without a write login")]
    public void AddLegacy_ShouldRegisterAddressWriteBack()
    {
        // Arrange
        var builder = WebApplication.CreateSlimBuilder(
            new WebApplicationOptions { EnvironmentName = Environments.Development });
        builder.Configuration.Sources.Clear();

        // Act
        builder.AddLegacy();

        // Assert
        using var serviceProvider = builder.Services.BuildServiceProvider();
        serviceProvider.GetRequiredService<ISoftwareAddressWriteBack>().IsEnabled.ShouldBeFalse();
    }

    [Fact(DisplayName = "UseLegacyWeeklySync should register the weekly job in Eastern time when a connection string is set")]
    public void UseLegacyWeeklySync_ShouldRegisterRecurringJob_WhenConnectionStringIsSet()
    {
        // Arrange
        Hangfire.Common.Job? registeredJob = null;
        string? registeredId = null;
        string? registeredCron = null;
        Hangfire.RecurringJobOptions? registeredOptions = null;

        var manager = new Mock<Hangfire.IRecurringJobManager>(MockBehavior.Strict);
        manager
            .Setup(m => m.AddOrUpdate(It.IsAny<string>(), It.IsAny<Hangfire.Common.Job>(), It.IsAny<string>(), It.IsAny<Hangfire.RecurringJobOptions>()))
            .Callback<string, Hangfire.Common.Job, string, Hangfire.RecurringJobOptions>((id, job, cron, options) =>
            {
                registeredId = id;
                registeredJob = job;
                registeredCron = cron;
                registeredOptions = options;
            });

        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:ConnectionString"] = "data source=test;initial catalog=neba"
        });
        builder.Services.AddSingleton(manager.Object);
        using var app = builder.Build();

        // Act
        app.UseLegacyWeeklySync();

        // Assert
        registeredId.ShouldBe(Neba.Api.Legacy.Sync.WeeklyLegacySync.RecurringJobId);
        registeredCron.ShouldBe(Neba.Api.Legacy.Sync.WeeklyLegacySync.Cron);
        registeredJob.ShouldNotBeNull();
        registeredJob.Type.ShouldBe(typeof(Neba.Api.Legacy.Sync.WeeklyLegacySyncJob));
        registeredOptions.ShouldNotBeNull();
        registeredOptions.TimeZone.ShouldBe(LegacyTimeZones.Eastern);
    }

    [Fact(DisplayName = "UseLegacyWeeklySync should remove the weekly job when the connection string is blank")]
    public void UseLegacyWeeklySync_ShouldRemoveRecurringJob_WhenConnectionStringIsBlank()
    {
        // Arrange
        var manager = new Mock<Hangfire.IRecurringJobManager>(MockBehavior.Strict);
        manager.Setup(m => m.RemoveIfExists(Neba.Api.Legacy.Sync.WeeklyLegacySync.RecurringJobId));
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton(manager.Object);
        using var app = builder.Build();

        // Act
        app.UseLegacyWeeklySync();

        // Assert — the strict mock throws on AddOrUpdate, so reaching here means nothing registered
        manager.Invocations.ShouldHaveSingleItem().Method.Name.ShouldBe(nameof(Hangfire.IRecurringJobManager.RemoveIfExists));
    }

    [Fact(DisplayName = "UseLegacySsnBackfillJobs should register the dry-run and real backfill jobs, neither firing on its own")]
    public void UseLegacySsnBackfillJobs_ShouldRegisterBothNeverFiring()
    {
        // Arrange
        var registered = new List<(string Id, Hangfire.Common.Job Job, string Cron)>();
        var manager = new Mock<Hangfire.IRecurringJobManager>(MockBehavior.Strict);
        manager
            .Setup(m => m.AddOrUpdate(It.IsAny<string>(), It.IsAny<Hangfire.Common.Job>(), It.IsAny<string>(), It.IsAny<Hangfire.RecurringJobOptions>()))
            .Callback<string, Hangfire.Common.Job, string, Hangfire.RecurringJobOptions>((id, job, cron, _) => registered.Add((id, job, cron)));

        var builder = WebApplication.CreateSlimBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Legacy:ConnectionString"] = "data source=test;initial catalog=neba"
        });
        builder.Services.AddSingleton(manager.Object);
        using var app = builder.Build();

        // Act
        app.UseLegacySsnBackfillJobs();

        // Assert
        registered.Select(r => r.Id).ShouldBe(["legacy-ssn-backfill-dry-run", "legacy-ssn-backfill"]);
        registered.ShouldAllBe(r => r.Cron == Hangfire.Cron.Never());
        registered.ShouldAllBe(r => r.Job.Type == typeof(Neba.Api.Legacy.Bowlers.BowlerSsnBackfillJob));
        registered.Select(r => (bool)r.Job.Args[0]!).ShouldBe([true, false]);
    }

    [Fact(DisplayName = "UseLegacySsnBackfillJobs should remove both backfill jobs when the connection string is blank")]
    public void UseLegacySsnBackfillJobs_ShouldRemoveBoth_WhenNoConnectionString()
    {
        // Arrange
        var manager = new Mock<Hangfire.IRecurringJobManager>(MockBehavior.Strict);
        manager.Setup(m => m.RemoveIfExists(Neba.Api.Legacy.Bowlers.BowlerSsnBackfillJob.DryRunRecurringJobId));
        manager.Setup(m => m.RemoveIfExists(Neba.Api.Legacy.Bowlers.BowlerSsnBackfillJob.RecurringJobId));
        var builder = WebApplication.CreateSlimBuilder();
        builder.Services.AddSingleton(manager.Object);
        using var app = builder.Build();

        // Act
        app.UseLegacySsnBackfillJobs();

        // Assert: the strict mock throws on AddOrUpdate, so reaching here means nothing registered.
        manager.Invocations.Count.ShouldBe(2);
        manager.Invocations.ShouldAllBe(i => i.Method.Name == nameof(Hangfire.IRecurringJobManager.RemoveIfExists));
    }
}