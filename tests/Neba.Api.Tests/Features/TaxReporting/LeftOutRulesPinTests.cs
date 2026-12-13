using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.TaxReporting;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Bowlers;
using Neba.TestFactory.Contact;
using Neba.TestFactory.Infrastructure;
using Neba.TestFactory.Seasons;
using Neba.TestFactory.TaxReporting;
using Neba.TestFactory.Tournaments;

namespace Neba.Api.Tests.Features.TaxReporting;

// The reader's SQL copies LeftOutRules.ReasonsFor; this pins the two together.
[IntegrationTest]
[Component("TaxReporting")]
public sealed class LeftOutRulesPinTests(AppDbContextFixture fixture)
    : IClassFixture<AppDbContextFixture>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public async ValueTask DisposeAsync() => await fixture.ResetAsync();

    [Fact(DisplayName = "The reader's SQL should leave out the same bowlers, for the same reasons, as LeftOutRules.ReasonsFor")]
    public async Task LeftOutSql_ShouldMatchLeftOutRules()
    {
        // Arrange
        var ct = TestContext.Current.CancellationToken;
        var us = AddressFactory.CreateUsAddress(coordinates: AddressFactory.ValidCoordinates);
        var canada = AddressFactory.CreateCanadianAddress(coordinates: AddressFactory.ValidCoordinates);
        Bowler[] bowlers =
        [
            BowlerFactory.Create(address: us),
            BowlerFactory.Create(address: canada),
            BowlerFactory.Create(),
            BowlerFactory.Create(address: us, isDeceased: true),
            BowlerFactory.Create(address: canada, isDeceased: true),
            BowlerFactory.Create(isDeceased: true)
        ];
        var season = SeasonFactory.Create();
        var tournament = TournamentFactory.Create(
            startDate: new DateOnly(2026, 6, 6),
            endDate: new DateOnly(2026, 6, 7),
            seasonId: season.Id,
            status: TournamentStatus.Completed,
            results: [.. bowlers.Select((b, i) => TournamentResultFactory.Create(bowlerId: b.Id, place: i + 1, prizeMoney: 100m * (i + 1)))]);
        await using (var seed = fixture.CreateDbContext())
        {
            seed.Seasons.Add(season);
            seed.Bowlers.AddRange(bowlers);
            seed.Tournaments.Add(tournament);
            await seed.SaveChangesAsync(ct);
        }

        var expected = bowlers.ToDictionary(b => b.Id, b => LeftOutRules.ReasonsFor(b.IsDeceased, b.Address?.Country));
        await using var db = fixture.CreateDbContext();
        var reader = new YearlyEarningsReader(db, new SsnOnFile(db));

        // Act
        var all = await reader.ListAsync(2026, threshold: null, YearlyEarningsFilter.All, null,
            new PageQuery { Page = 1, PageSize = 100 }, ct);
        var leftOut = await reader.ListAsync(2026, threshold: null, YearlyEarningsFilter.LeftOut, null,
            new PageQuery { Page = 1, PageSize = 100 }, ct);

        // Assert
        all.Items.Count.ShouldBe(bowlers.Length);
        foreach (var item in all.Items)
        {
            item.LeftOutReasons.ShouldBe(expected[item.BowlerId], ignoreOrder: true);
        }

        leftOut.Items.Select(item => item.BowlerId)
            .ShouldBe(expected.Where(pair => pair.Value.Count > 0).Select(pair => pair.Key), ignoreOrder: true);
    }
}