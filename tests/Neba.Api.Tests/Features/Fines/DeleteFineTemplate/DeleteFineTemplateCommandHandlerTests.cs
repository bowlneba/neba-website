using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Fines.DeleteFineTemplate;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Tests.Features.Series;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Fines.DeleteFineTemplate;

[IntegrationTest]
[Component("Fines")]
public sealed class DeleteFineTemplateCommandHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    private readonly AppDbContext _dbContext = fixture.CreateDbContext();

    public async ValueTask InitializeAsync()
        => await fixture.ResetAsync();

    public async ValueTask DisposeAsync()
    {
        await fixture.ResetAsync();
        await _dbContext.DisposeAsync();
    }

    private readonly FakeLogger<DeleteFineTemplateCommandHandler> _logger = new();

    private async Task<FineTemplate> SeedAsync(string? name = null, bool isRetired = false)
    {
        var template = FineTemplateFactory.Create(name: name, isRetired: isRetired);
        await using var context = fixture.CreateDbContext();
        context.FineTemplates.Add(template);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return template;
    }

    private async Task GiveAsync(FineTemplate template)
    {
        var ct = TestContext.Current.CancellationToken;
        await using var context = fixture.CreateDbContext();
        var season = SeasonFactory.Create();
        var bowler = BowlerFactory.Create();
        var tournament = TournamentFactory.Create(seasonId: season.Id);
        context.Add(season);
        context.Add(bowler);
        context.Add(tournament);
        await context.SaveChangesAsync(ct);

        // The template is already saved, so only its ID is used here.
        context.BowlerFines.Add(BowlerFineFactory.Create(bowler.Id, template, givenTournamentId: tournament.Id));
        await context.SaveChangesAsync(ct);
    }

    private Task<ErrorOr<Deleted>> HandleAsync(FineTemplateId id, AppDbContext? context = null)
        => new DeleteFineTemplateCommandHandler(context ?? _dbContext, _logger)
            .HandleAsync(new DeleteFineTemplateCommand { FineTemplateId = id }, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "HandleAsync should delete a fine never given")]
    public async Task HandleAsync_ShouldDelete_WhenNeverGiven()
    {
        // Arrange
        var template = await SeedAsync();

        // Act
        var result = await HandleAsync(template.Id);

        // Assert
        result.IsError.ShouldBeFalse();
        (await _dbContext.FineTemplates.CountAsync(TestContext.Current.CancellationToken)).ShouldBe(0);
    }

    [Fact(DisplayName = "HandleAsync should report success for a fine already gone")]
    public async Task HandleAsync_ShouldSucceed_WhenMissing()
    {
        // Arrange

        // Act
        var result = await HandleAsync(FineTemplateId.New());

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "HandleAsync should refuse to delete a fine that has been given")]
    public async Task HandleAsync_ShouldRefuse_WhenGiven()
    {
        // Arrange
        var template = await SeedAsync();
        await GiveAsync(template);

        // Act
        var result = await HandleAsync(template.Id);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.HasBeenGiven);
    }

    [Fact(DisplayName = "HandleAsync should refuse when the fine is given between the check and the delete")]
    public async Task HandleAsync_ShouldRefuse_WhenGivenDuringDelete()
    {
        // Arrange
        var template = await SeedAsync();
        await using var context = fixture.CreateDbContext(new BeforeSaveInterceptor(async _ => await GiveAsync(template)));

        // Act
        var result = await HandleAsync(template.Id, context);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.HasBeenGiven);
        _logger.LatestRecord.Level.ShouldBe(LogLevel.Information);
        _logger.LatestRecord.Message.ShouldContain("was given while it was being deleted");
    }

    [Fact(DisplayName = "HandleAsync should refuse when someone else changes the fine during the delete")]
    public async Task HandleAsync_ShouldRefuse_WhenChangedDuringDelete()
    {
        // Arrange
        var template = await SeedAsync();
        await using var context = fixture.CreateDbContext(new BeforeSaveInterceptor(async ct =>
        {
            await using var other = fixture.CreateDbContext();
            var same = await other.FineTemplates.SingleAsync(t => t.Id == template.Id, ct);
            same.Update("Renamed", same.Description, same.DefaultAmount, same.IsRetired);
            await other.SaveChangesAsync(ct);
        }));

        // Act
        var result = await HandleAsync(template.Id, context);

        // Assert
        result.FirstError.ShouldBe(FineTemplateErrors.ConcurrentChange);
        _logger.LatestRecord.Message.ShouldStartWith("A fine changed while it was being saved");
    }
}