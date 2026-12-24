using Neba.Api.Features.Fines.ListTournamentFines;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;
using Neba.TestFactory.Infrastructure;

namespace Neba.Api.Tests.Features.Fines.ListTournamentFines;

[IntegrationTest]
[Component("Fines")]
public sealed class ListTournamentFinesQueryHandlerTests(AppDbContextFixture fixture)
    : FineDatabaseTestBase(fixture), IClassFixture<AppDbContextFixture>
{
    [Fact(DisplayName = "The list should hold each fine given or paid at the tournament once")]
    public async Task HandleAsync_ShouldReturnGivenAndPaidHere()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var earlier = await SeedTournamentAsync(new DateOnly(2027, 1, 9));
        var here = await SeedTournamentAsync(new DateOnly(2027, 2, 6));
        var other = await SeedTournamentAsync(new DateOnly(2027, 3, 6));
        var squadId = here.Squads.Single().Id;

        var givenHere = Fine(await SeedBowlerAsync("Adams"), here, squadId);
        var paidHere = BowlerFineFactory.CreatePaid(
            Fine(await SeedBowlerAsync("Baker"), earlier), here.StartDate, here.Id);
        var both = BowlerFineFactory.CreatePaid(Fine(await SeedBowlerAsync("Cole"), here), here.StartDate, here.Id);
        var elsewhere = Fine(await SeedBowlerAsync("Dunn"), other);
        await SaveAsync(givenHere, paidHere, both, elsewhere);

        // Act
        var result = await new ListTournamentFinesQueryHandler(DbContext)
            .HandleAsync(new ListTournamentFinesQuery { TournamentId = here.Id }, ct);

        // Assert
        result.Value.Select(fine => fine.Id).ShouldBe([givenHere.Id, both.Id, paidHere.Id], ignoreOrder: true);
        var first = result.Value.Single(fine => fine.Id == givenHere.Id);
        first.GivenTournamentName.ShouldBe(here.Name);
        first.GivenSquadStartsAt.ShouldBe(here.Squads.Single().BowlingDateTimeUtc);
        first.Version.ShouldBeGreaterThan(0u);
    }

    [Fact(DisplayName = "An unknown tournament should be not found")]
    public async Task HandleAsync_ShouldReturnNotFound_WhenTournamentIsMissing()
    {
        // Arrange
        var query = new ListTournamentFinesQuery { TournamentId = TournamentId.New() };

        // Act
        var result = await new ListTournamentFinesQueryHandler(DbContext).HandleAsync(query, TestContext.Current.CancellationToken);

        // Assert
        result.IsError.ShouldBeTrue();
        result.FirstError.Code.ShouldBe("BowlerFine.Tournament.NotFound");
    }

}
