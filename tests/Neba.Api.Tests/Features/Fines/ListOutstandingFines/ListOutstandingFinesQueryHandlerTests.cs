using Neba.Api.Features.Fines.ListOutstandingFines;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.ListOutstandingFines;

[IntegrationTest]
[Component("Fines")]
public sealed class ListOutstandingFinesQueryHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    [Fact(DisplayName = "The list should hold the unpaid fines of registered bowlers, once each, from no later tournament")]
    public async Task HandleAsync_ShouldReturnWhatRegisteredBowlersOwe()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlier = await SeedTournamentAsync(new DateOnly(2027, 1, 9));
        var here = await SeedTournamentAsync(new DateOnly(2027, 2, 6), squads: 2);
        var later = await SeedTournamentAsync(new DateOnly(2027, 3, 6));
        var squads = here.Squads.ToList();

        var reserved = await SeedBowlerAsync("Adams");
        var twice = await SeedBowlerAsync("Baker");
        var absent = await SeedBowlerAsync("Cole");
        await RegisterAsync(reserved, squads[0], RegistrationStatus.Reserved);
        await RegisterAsync(twice, squads[0]);
        await RegisterAsync(twice, squads[1]);

        var owedByReserved = Fine(reserved, earlier);
        var owedByTwice = Fine(twice, earlier);
        var paid = BowlerFineFactory.CreatePaid(Fine(twice, earlier), earlier.StartDate, earlier.Id);
        var waived = BowlerFineFactory.CreateWaived(Fine(twice, earlier));
        var fromLater = Fine(twice, later);
        var owedByAbsent = Fine(absent, earlier);
        await SaveAsync(owedByReserved, owedByTwice, paid, waived, fromLater, owedByAbsent);

        // Act
        var result = await new ListOutstandingFinesQueryHandler(DbContext)
            .HandleAsync(new ListOutstandingFinesQuery { TournamentId = here.Id }, ct);

        // Assert
        result.Value.Select(fine => fine.Id).ShouldBe([owedByReserved.Id, owedByTwice.Id]);
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var query = new ListOutstandingFinesQuery { TournamentId = TournamentId.New() };

        // Act
        var result = await new ListOutstandingFinesQueryHandler(DbContext).HandleAsync(query, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("BowlerFine.Tournament.NotFound");
    }

}
