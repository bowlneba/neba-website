using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

using Neba.Api.Database;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.GiveFine;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Tests.Features.Series;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.GiveFine;

[IntegrationTest]
[Component("Fines")]
public sealed class GiveFineCommandHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    // 11 PM Eastern on January 8 is already January 9 in UTC.
    private static readonly DateTimeOffset LateEvening = new(2027, 1, 9, 4, 0, 0, TimeSpan.Zero);

    private async Task<GiveFineCommand> SeedAsync(DateOnly? day = null, bool isDeceased = false)
    {
        var bowler = await SeedBowlerAsync("Adams", isDeceased);
        var tournament = await SeedTournamentAsync(day ?? new DateOnly(2027, 1, 8));

        return new GiveFineCommand
        {
            TournamentId = tournament.Id,
            BowlerId = bowler.Id,
            FineTemplateId = Template.Id,
            Amount = 10m,
            SquadId = tournament.Squads.Single().Id
        };
    }

    private readonly FakeLogger<GiveFineCommandHandler> _logger = new();

    private Task<ErrorOr<BowlerFineId>> HandleAsync(GiveFineCommand command, AppDbContext? context = null)
        => new GiveFineCommandHandler(
                context ?? DbContext, new FakeTimeProvider(LateEvening), _logger)
            .HandleAsync(command, TestContext.Current.CancellationToken);

    [Fact(DisplayName = "HandleAsync should save the fine with the name from the list")]
    public async Task HandleAsync_ShouldSave()
    {
        // Arrange
        var command = await SeedAsync();

        // Act
        var result = await HandleAsync(command);

        // Assert
        var saved = await DbContext.BowlerFines.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken);
        saved.Id.ShouldBe(result.Value);
        saved.Name.ShouldBe(Template.Name);
        saved.GivenSquadId.ShouldBe(command.SquadId);
    }

    [Fact(DisplayName = "HandleAsync should use the Eastern date, so tomorrow's tournament has not started")]
    public async Task HandleAsync_ShouldUseEasternDate()
    {
        // Arrange
        var command = await SeedAsync(new DateOnly(2027, 1, 9));

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TournamentNotStarted);
    }

    [Fact(DisplayName = "HandleAsync should say an unknown tournament is not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var command = await SeedAsync() with { TournamentId = TournamentId.New() };

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.FirstError.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact(DisplayName = "HandleAsync should refuse an unknown bowler")]
    public async Task HandleAsync_ShouldRefuse_WhenBowlerIsMissing()
    {
        // Arrange
        var command = await SeedAsync() with { BowlerId = BowlerId.New() };

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.BowlerNotSelectable);
    }

    [Fact(DisplayName = "HandleAsync should refuse a deceased bowler")]
    public async Task HandleAsync_ShouldRefuse_WhenBowlerIsDeceased()
    {
        // Arrange
        var command = await SeedAsync(isDeceased: true);

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.BowlerNotSelectable);
    }

    [Fact(DisplayName = "HandleAsync should refuse a fine that is not in the list")]
    public async Task HandleAsync_ShouldRefuse_WhenTemplateIsMissing()
    {
        // Arrange
        var command = await SeedAsync() with { FineTemplateId = FineTemplateId.New() };

        // Act
        var result = await HandleAsync(command);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TemplateNotFound);
    }

    [Fact(DisplayName = "HandleAsync should refuse a fine deleted from the list during the save")]
    public async Task HandleAsync_ShouldRefuse_WhenTemplateDeletedDuringSave()
    {
        // Arrange
        var command = await SeedAsync();
        await using var context = NewContext(new BeforeSaveInterceptor(async ct =>
        {
            await using var other = NewContext();
            await other.Database.ExecuteSqlRawAsync("DELETE FROM app.fine_templates", ct);
        }));

        // Act
        var result = await HandleAsync(command, context);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TemplateNotFound);
        _logger.LatestRecord.Message.ShouldContain("left the list");
    }
}