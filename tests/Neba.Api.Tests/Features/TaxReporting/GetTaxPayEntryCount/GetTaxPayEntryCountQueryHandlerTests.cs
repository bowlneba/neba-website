using Neba.Api.Contracts.TaxReporting;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.GetTaxPayEntryCount;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.GetTaxPayEntryCount;

[IntegrationTest]
[Component("TaxReporting")]
public sealed class GetTaxPayEntryCountQueryHandlerTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private async Task<TaxPayEntryCountDto> HandleAsync(CancellationToken ct)
    {
        await using var db = fixture.CreateDbContext();

        return await new GetTaxPayEntryCountQueryHandler(new TaxPayEntryCountReader(db))
            .HandleAsync(GetTaxPayEntryCountQueryFactory.Create(year: 2026), ct);
    }

    [Fact(DisplayName = "HandleAsync should return the lines by end date with the total and the gaps")]
    public async Task HandleAsync_ShouldReturnLinesTotalAndGaps()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var season = await TaxPaySeed.SeedSeasonAsync(fixture, ct);
        var bowlers = await TaxPaySeed.SeedBowlersAsync(fixture, 2, ct);
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 9, 1), ct, status: TournamentStatus.Scheduled, name: "Unfinished");
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 6, 1), ct, type: TournamentType.Baker, name: "Missing");
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 3, 1), ct, resultsRecorded: false, name: "Empty");
        await TaxPaySeed.SeedTournamentAsync(
            fixture, season, new DateOnly(2026, 2, 1), ct, squads: [bowlers], type: TournamentType.Singles, name: "Scored");

        // Act
        var dto = await HandleAsync(ct);

        // Assert
        dto.Year.ShouldBe(2026);
        dto.TotalEntries.ShouldBe(2);
        dto.IsFinal.ShouldBeFalse();
        dto.Tournaments.Select(line => (line.Name, line.Gap)).ShouldBe(
        [
            ("Scored", null),
            ("Empty", TaxPayCountGapValues.NoResults),
            ("Missing", TaxPayCountGapValues.CountMissing),
            ("Unfinished", TaxPayCountGapValues.Unfinished),
        ]);
        dto.Tournaments[0].Source.ShouldBe(TaxPayEntrySourceValues.SquadScores);
        dto.Tournaments[2].Source.ShouldBe(TaxPayEntrySourceValues.SoftwareCheckIns);
    }
}
