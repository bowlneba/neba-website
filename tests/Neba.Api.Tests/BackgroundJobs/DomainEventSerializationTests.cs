using System.Diagnostics.CodeAnalysis;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Seasons.Domain;
using Neba.Api.Features.Stats.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.SaveFinalsReports;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using Newtonsoft.Json;

namespace Neba.Api.Tests.BackgroundJobs;

[UnitTest]
[Component("BackgroundJobs")]
public sealed class DomainEventSerializationTests
{
    [SuppressMessage("Security", "CA2326:Do not use TypeNameHandling values other than None", Justification = "Mirrors Hangfire's own serializer settings; test data is trusted.")]
    [SuppressMessage("Security", "CA2327:Do not use insecure JsonSerializerSettings", Justification = "Mirrors Hangfire's own serializer settings; test data is trusted.")]
    // Mirrors Hangfire's UseRecommendedSerializerSettings(), without mutating its process-wide global state.
    private static readonly JsonSerializerSettings HangfireSettings = new()
    {
        TypeNameHandling = TypeNameHandling.Auto,
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
    };

    [Fact(DisplayName = "TournamentResultsRecorded should round-trip through Hangfire serialization")]
    public void TournamentResultsRecorded_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new TournamentResultsRecorded { TournamentId = TournamentId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
    }

    [Fact(DisplayName = "TournamentSquadsChanged should round-trip through Hangfire serialization")]
    public void TournamentSquadsChanged_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new TournamentSquadsChanged { TournamentId = TournamentId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
    }

    [Fact(DisplayName = "SquadScoresReplaced should round-trip through Hangfire serialization")]
    public void SquadScoresReplaced_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new SquadScoresReplaced { TournamentId = TournamentId.New(), SquadId = SquadId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
        result.SquadId.ShouldNotBe(SquadId.Empty);
    }

    [Fact(DisplayName = "MatchPlayReplaced should round-trip through Hangfire serialization")]
    public void MatchPlayReplaced_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new MatchPlayReplaced { TournamentId = TournamentId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
        result.TournamentId.ShouldNotBe(TournamentId.Empty);
    }

    [Fact(DisplayName = "PlacementMatchPlayReplaced should round-trip through Hangfire serialization")]
    public void PlacementMatchPlayReplaced_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new PlacementMatchPlayReplaced { TournamentId = TournamentId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
        result.TournamentId.ShouldNotBe(TournamentId.Empty);
    }

    [Fact(DisplayName = "FinalsReportsOutdated should round-trip through Hangfire serialization")]
    public void FinalsReportsOutdated_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new FinalsReportsOutdated { TournamentId = TournamentId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
        result.TournamentId.ShouldNotBe(TournamentId.Empty);
    }

    [Fact(DisplayName = "SaveFinalsReportJob should round-trip through Hangfire serialization")]
    public void SaveFinalsReportJob_ShouldRoundTrip()
    {
        // Arrange
        var job = new SaveFinalsReportJob { TournamentId = TournamentId.New(), Report = "cut-sheet" };

        // Act
        var result = RoundTrip(job);

        // Assert
        result.ShouldBe(job);
        result.TournamentId.ShouldNotBe(TournamentId.Empty);
    }

    [Fact(DisplayName = "FinishedScoresReplaced should round-trip through Hangfire serialization")]
    public void FinishedScoresReplaced_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new FinishedScoresReplaced { TournamentId = TournamentId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
        result.TournamentId.ShouldNotBe(TournamentId.Empty);
    }

    [Fact(DisplayName = "SeasonStatsGenerated should round-trip through Hangfire serialization")]
    public void SeasonStatsGenerated_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new SeasonStatsGenerated { SeasonId = SeasonId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
    }

    [Fact(DisplayName = "BowlerAddressSendRequested should round-trip through Hangfire serialization")]
    public void BowlerAddressSendRequested_ShouldRoundTrip()
    {
        // Arrange
        var domainEvent = new BowlerAddressSendRequested { BowlerId = BowlerId.New() };

        // Act
        var result = RoundTrip(domainEvent);

        // Assert
        result.ShouldBe(domainEvent);
        result.BowlerId.ShouldNotBe(BowlerId.Empty);
    }

    [Fact(DisplayName = "A TiedMatch from FindNewTies should round-trip through Hangfire serialization")]
    public void TiedMatch_ShouldRoundTrip()
    {
        // Arrange
        var tie = TournamentFactory.Create().FindNewTies(MatchPlayDefinitionFactory.Create(matches:
        [
            MatchPlayDefinitionFactory.Match(side: MatchBracketSide.Losers, competitors:
            [
                MatchPlayDefinitionFactory.Competitor(won: true),
                MatchPlayDefinitionFactory.Competitor(),
            ]),
        ])).ShouldHaveSingleItem();

        // Act
        var result = RoundTrip(tie);

        // Assert
        result.BracketSide.ShouldBe(MatchBracketSide.Losers.Value);
        result.Round.ShouldBe(tie.Round);
        result.BowlerIds.ShouldBe(tie.BowlerIds);
    }

    private static T RoundTrip<T>(T value)
    {
        var json = JsonConvert.SerializeObject(value, HangfireSettings);
        return JsonConvert.DeserializeObject<T>(json, HangfireSettings)!;
    }
}