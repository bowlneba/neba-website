using Neba.Api.Features.Fines.ListRegisteredBowlers;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.ListRegisteredBowlers;

[IntegrationTest]
[Component("Fines")]
public sealed class ListRegisteredBowlersQueryHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    [Fact(DisplayName = "The list should hold each living registered bowler once, by name")]
    public async Task HandleAsync_ShouldReturnLivingBowlersOnce()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var here = await SeedTournamentAsync(new DateOnly(2027, 2, 6), squads: 2);
        var squads = here.Squads.ToList();
        var second = await SeedBowlerAsync("Baker");
        var first = await SeedBowlerAsync("Adams");
        var deceased = await SeedBowlerAsync("Cole", isDeceased: true);
        await SeedBowlerAsync("Dunn");
        await RegisterAsync(second, squads[0]);
        await RegisterAsync(second, squads[1]);
        await RegisterAsync(first, squads[1], RegistrationStatus.Reserved);
        await RegisterAsync(deceased, squads[0]);

        // Act
        var result = await new ListRegisteredBowlersQueryHandler(DbContext)
            .HandleAsync(new ListRegisteredBowlersQuery { TournamentId = here.Id }, ct);

        // Assert
        result.Value.Select(bowler => bowler.Id).ShouldBe([first.Id, second.Id]);
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var query = new ListRegisteredBowlersQuery { TournamentId = TournamentId.New() };

        // Act
        var result = await new ListRegisteredBowlersQueryHandler(DbContext).HandleAsync(query, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("BowlerFine.Tournament.NotFound");
    }

}
