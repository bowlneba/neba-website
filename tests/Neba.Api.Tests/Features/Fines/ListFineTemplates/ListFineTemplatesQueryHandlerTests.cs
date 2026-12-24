using ErrorOr;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Fines.ListFineTemplates;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.Fines.ListFineTemplates;

[IntegrationTest]
[Component("Fines")]
public sealed class ListFineTemplatesQueryHandlerTests(AppDbContextFixture fixture)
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

    [Fact(DisplayName = "The list should be by name with retired fines last, saying which have been given")]
    public async Task HandleAsync_ShouldOrderAndFlag()
    {
        // Arrange
        await SeedAsync("Zebra");
        await SeedAsync("Alpha", isRetired: true);
        var given = await SeedAsync("Mango");
        await GiveAsync(given);

        // Act
        var result = await new ListFineTemplatesQueryHandler(_dbContext)
            .HandleAsync(new ListFineTemplatesQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.Select(template => template.Name).ShouldBe(["Mango", "Zebra", "Alpha"]);
        result.Select(template => template.HasBeenGiven).ShouldBe([true, false, false]);
        result.ShouldAllBe(template => template.Version > 0);
    }
}
