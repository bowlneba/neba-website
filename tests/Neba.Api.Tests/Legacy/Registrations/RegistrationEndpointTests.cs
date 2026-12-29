using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Json;

using FluentValidation;

using Hangfire;
using Hangfire.Common;
using Hangfire.States;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Neba.Api.Legacy;
using Neba.Api.Legacy.BowlerMemberships;
using Neba.Api.Legacy.Bowlers;
using Neba.Api.Legacy.HallOfFame;
using Neba.Api.Legacy.Registrations;
using Neba.Api.Legacy.Seasons.Complete;
using Neba.Api.Legacy.Tournaments;
using Neba.Api.Legacy.Tournaments.Complete;
using Neba.Api.Legacy.Tournaments.Stats;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy.Registrations;

[UnitTest]
[Component("Legacy")]
public sealed class RegistrationRequestValidatorTests
{
    [Theory(DisplayName = "Every registration validator accepts only a positive check-in ID")]
    [InlineData(1, true, TestDisplayName = "Positive ID")]
    [InlineData(0, false, TestDisplayName = "Zero")]
    [InlineData(-1, false, TestDisplayName = "Negative")]
    public void Validators_ShouldRequirePositiveId(int checkInId, bool expected)
    {
        // Arrange

        // Act
        bool[] results =
        [
            new NewRegistrationRequestValidator().Validate(new NewRegistrationRequest(checkInId)).IsValid,
            new UpdateRegistrationRequestValidator().Validate(new UpdateRegistrationRequest(checkInId)).IsValid,
            new DeleteRegistrationRequestValidator().Validate(new DeleteRegistrationRequest(checkInId)).IsValid
        ];

        // Assert
        results.ShouldBe([expected, expected, expected]);
    }
}

[SuppressMessage("Design", "CA2213:Disposable fields should be disposed", Justification = "_app is intentionally never disposed - see DisposeAsync.")]
[IntegrationTest]
[Component("Legacy")]
public sealed class RegistrationEndpointTests : IAsyncLifetime
{
    private const string ValidApiKey = "test-legacy-api-key";

    private WebApplication _app = null!;
    private Mock<IBackgroundJobClient> _jobsMock = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();

        _jobsMock = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        builder.Services.AddSingleton(_jobsMock.Object);
        builder.Services.AddScoped<IValidator<NewRegistrationRequest>, NewRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateRegistrationRequest>, UpdateRegistrationRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteRegistrationRequest>, DeleteRegistrationRequestValidator>();
        // MapLegacyGroup() maps every endpoint in the group, and an unregistered sibling validator
        // throws when route metadata builds on the first request.
        builder.Services.AddScoped<IValidator<NewBowlerMembershipRequest>, NewBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateBowlerMembershipRequest>, UpdateBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<DeleteBowlerMembershipRequest>, DeleteBowlerMembershipRequestValidator>();
        builder.Services.AddScoped<IValidator<NewBowlerRequest>, NewBowlerRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateBowlerRequest>, UpdateBowlerRequestValidator>();
        builder.Services.AddScoped<IValidator<NewTournamentRequest>, NewTournamentRequestValidator>();
        builder.Services.AddScoped<IValidator<SyncSquadScoresRequest>, SyncSquadScoresRequestValidator>();
        builder.Services.AddScoped<IValidator<SyncMatchPlayRequest>, SyncMatchPlayRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteTournamentRequest>, CompleteTournamentRequestValidator>();
        builder.Services.AddScoped<IValidator<UpdateTournamentStatsRequest>, UpdateTournamentStatsRequestValidator>();
        builder.Services.AddScoped<IValidator<NewHallOfFameInductionRequest>, NewHallOfFameInductionRequestValidator>();
        builder.Services.AddScoped<IValidator<CompleteSeasonRequest>, CompleteSeasonRequestValidator>();
        builder.Services.AddSingleton(Options.Create(new LegacySettings { ApiKey = ValidApiKey }));

        _app = builder.Build();
        _app.MapLegacyGroup();

        await _app.StartAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await _app.StopAsync(TestContext.Current.CancellationToken);
    }

    [Theory(DisplayName = "POST /legacy/registrations returns 401 and queues nothing without the X-Api-Key header")]
    [InlineData("new", TestDisplayName = "New")]
    [InlineData("update", TestDisplayName = "Update")]
    [InlineData("delete", TestDisplayName = "Delete")]
    public async Task Post_ShouldReturn401_WhenApiKeyIsMissing(string action)
    {
        // Arrange
        using var client = _app.GetTestClient();

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/legacy/registrations/{action}", new { checkInId = 42 }, TestContext.Current.CancellationToken);

        // Assert - strict mock: any Create call would throw.
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "POST /legacy/registrations returns 400 and queues nothing for check-in ID 0")]
    [InlineData("new", TestDisplayName = "New")]
    [InlineData("update", TestDisplayName = "Update")]
    [InlineData("delete", TestDisplayName = "Delete")]
    public async Task Post_ShouldReturn400_WhenIdIsInvalid(string action)
    {
        // Arrange
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/legacy/registrations/{action}", new { checkInId = 0 }, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Theory(DisplayName = "POST /legacy/registrations returns 202 and enqueues the right job with no delay")]
    [InlineData("new", nameof(RegistrationSyncJob.UpsertAsync), TestDisplayName = "New")]
    [InlineData("update", nameof(RegistrationSyncJob.UpsertAsync), TestDisplayName = "Update")]
    [InlineData("delete", nameof(RegistrationSyncJob.DeleteAsync), TestDisplayName = "Delete")]
    public async Task Post_ShouldReturn202AndEnqueue_WhenRequestIsValid(string action, string method)
    {
        // Arrange
        Job? capturedJob = null;
        IState? capturedState = null;
        _jobsMock
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, state) =>
            {
                capturedJob = job;
                capturedState = state;
            })
            .Returns("job-1");
        using var client = _app.GetTestClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);

        // Act
        using var response = await client.PostAsJsonAsync(
            $"/legacy/registrations/{action}", new { checkInId = 42 }, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        capturedJob.ShouldNotBeNull();
        capturedJob.Type.ShouldBe(typeof(RegistrationSyncJob));
        capturedJob.Method.Name.ShouldBe(method);
        capturedJob.Args[0].ShouldBe(42);
        capturedState.ShouldBeOfType<EnqueuedState>();
    }
}