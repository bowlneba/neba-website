using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Tournaments;

using Match = Neba.Api.Features.Tournaments.Domain.Match;

namespace Neba.Api.Tests.Features.Tournaments.Domain;

[UnitTest]
[Component("Tournaments.MatchPlay")]
public sealed class TournamentMatchPlayTests
{
    private static readonly BowlerId First = BowlerId.New();
    private static readonly BowlerId Second = BowlerId.New();

    [Fact(DisplayName = "A team tournament has no match play")]
    public void CheckMatchPlay_ShouldReturnError_WhenTournamentIsTeam()
    {
        // Arrange
        var tournament = TournamentFactory.Create(tournamentType: TournamentType.Doubles);

        // Act
        var result = tournament.CheckMatchPlay(MatchPlayDefinitionFactory.Create());

        // Assert
        result.FirstError.ShouldBe(MatchPlayErrors.NotSingles);
    }

    [Theory(DisplayName = "A repeated finalist, seed or match is refused")]
    [InlineData("finalist", "Tournament.Finalists.Duplicated", TestDisplayName = "Finalist")]
    [InlineData("seed", "Tournament.Finalists.SeedDuplicated", TestDisplayName = "Seed")]
    [InlineData("match", "Tournament.Matches.Duplicated", TestDisplayName = "Match")]
    public void CheckMatchPlay_ShouldReturnError_WhenFinalistOrSeedOrMatchRepeats(string repeated, string code)
    {
        // Arrange
        var valid = Final();
        var definition = repeated switch
        {
            "finalist" => valid with { Finalists = [.. valid.Finalists, MatchPlayDefinitionFactory.Finalist(First)] },
            "seed" => valid with { Finalists = [.. valid.Finalists, MatchPlayDefinitionFactory.Finalist(seed: 1)] },
            _ => valid with { Matches = [.. valid.Matches, valid.Matches[0]] },
        };

        // Act
        var result = TournamentFactory.Create().CheckMatchPlay(definition);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Theory(DisplayName = "A bad finalist, match or competitor is refused before anything changes")]
    [InlineData("seed", "TournamentFinalist.Seed.Invalid", TestDisplayName = "Seed of 0")]
    [InlineData("number", "Match.Numbers.Invalid", TestDisplayName = "Match number of 0")]
    [InlineData("repeated", "Match.Competitors.Duplicated", TestDisplayName = "Competitor twice")]
    [InlineData("advancing", "Match.AdvancingCount.Invalid", TestDisplayName = "More advance than compete")]
    [InlineData("forfeit", "MatchCompetitor.WonAndForfeited", TestDisplayName = "Won and forfeited")]
    [InlineData("score", "MatchGameScore.Invalid", TestDisplayName = "Score over 300")]
    [InlineData("tiebreaker", "MatchCompetitor.TieBreakerScore.Invalid", TestDisplayName = "Negative tie breaker score")]
    public void CheckMatchPlay_ShouldReturnError_WhenARowIsInvalid(string bad, string code)
    {
        // Arrange
        var valid = Final();
        var match = valid.Matches[0];
        var winner = match.Competitors[0];
        var broken = bad switch
        {
            "seed" => valid with { Finalists = [.. valid.Finalists, MatchPlayDefinitionFactory.Finalist(seed: 0)] },
            "number" => valid with { Matches = [match with { MatchNumber = 0 }] },
            "repeated" => valid with { Matches = [match with { Competitors = [.. match.Competitors, match.Competitors[1]] }] },
            "advancing" => valid with { Matches = [match with { AdvancingCount = 3 }] },
            "forfeit" => valid with { Matches = [match with { Competitors = [winner with { Forfeited = true }, match.Competitors[1]] }] },
            "tiebreaker" => valid with { Matches = [match with { Competitors = [winner with { TieBreakerScore = -1 }, match.Competitors[1]] }] },
            _ => valid with
            {
                Matches = [match with { Competitors = [winner with { Scores = [new(1, winner.BowlerId, 301)] }, match.Competitors[1]] }],
            },
        };

        // Act
        var result = TournamentFactory.Create().CheckMatchPlay(broken);

        // Assert
        result.FirstError.Code.ShouldBe(code);
    }

    [Fact(DisplayName = "A competitor who is not a finalist is refused")]
    public void CheckMatchPlay_ShouldReturnError_WhenCompetitorIsNotAFinalist()
    {
        // Arrange
        var definition = Final() with { Finalists = [MatchPlayDefinitionFactory.Finalist(First)] };

        // Act
        var result = TournamentFactory.Create().CheckMatchPlay(definition);

        // Assert
        result.FirstError.Code.ShouldBe("Match.Competitors.NotFinalist");
    }

    [Fact(DisplayName = "More winners than advance is refused")]
    public void CheckMatchPlay_ShouldReturnError_WhenWinnersExceedAdvancing()
    {
        // Arrange
        var definition = Final(secondWon: true);

        // Act
        var result = TournamentFactory.Create().CheckMatchPlay(definition);

        // Assert
        result.FirstError.Code.ShouldBe("Match.AdvancingCount.Invalid");
    }

    [Fact(DisplayName = "A forfeit reason is carried to the new forfeit")]
    public void CheckMatchPlay_ShouldCarryForfeitReason_WhenForfeitRemains()
    {
        // Arrange
        var tournament = Saved(Final(secondForfeited: true, reason: "Left early"));

        // Act
        var result = tournament.CheckMatchPlay(Final(secondForfeited: true));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Matches[0].Competitors.Single(c => c.BowlerId == Second).ForfeitReason.ShouldBe("Left early");
    }

    [Fact(DisplayName = "A change that would lose a forfeit reason is refused")]
    public void CheckMatchPlay_ShouldReturnError_WhenForfeitReasonWouldBeDropped()
    {
        // Arrange
        var tournament = Saved(Final(secondForfeited: true, reason: "Left early"));

        // Act
        var result = tournament.CheckMatchPlay(Final());

        // Assert
        result.FirstError.Code.ShouldBe("Tournament.MatchPlay.ForfeitReasonDropped");
    }

    [Fact(DisplayName = "A seed the new definition cannot work out is kept")]
    public void CheckMatchPlay_ShouldKeepExistingSeed_WhenDefinitionHasNone()
    {
        // Arrange
        var tournament = Saved(Final());
        var unseeded = Final() with
        {
            Finalists = [MatchPlayDefinitionFactory.Finalist(First), MatchPlayDefinitionFactory.Finalist(Second, 1)],
        };

        // Act
        var result = tournament.CheckMatchPlay(unseeded);

        // Assert
        result.IsError.ShouldBeFalse();
        // First's old seed 1 now belongs to Second, so it is not kept.
        result.Value.Finalists.Select(f => f.Seed).ShouldBe([null, 1]);
        tournament.CheckMatchPlay(Final() with
        {
            Finalists = [MatchPlayDefinitionFactory.Finalist(First), MatchPlayDefinitionFactory.Finalist(Second)],
        }).Value.Finalists.Select(f => f.Seed).ShouldBe([1, 2]);
    }

    [Fact(DisplayName = "A failed check changes nothing")]
    public void CheckMatchPlay_ShouldChangeNothing_WhenItFails()
    {
        // Arrange
        var tournament = Saved(Final());
        var matchIds = tournament.Matches.Select(m => m.Id).ToList();

        // Act
        var result = tournament.CheckMatchPlay(Final(secondWon: true));

        // Assert
        result.IsError.ShouldBeTrue();
        tournament.Finalists.Select(f => f.Seed).ShouldBe([1, 2]);
        tournament.Matches.Select(m => m.Id).ShouldBe(matchIds);
    }

    [Fact(DisplayName = "Changed seeds are cleared first and finalist ids stay")]
    public void PrepareFinalists_ShouldClearChangedSeedsAndKeepIds()
    {
        // Arrange
        var tournament = Saved(Final());
        var ids = tournament.Finalists.Select(f => f.Id).ToList();
        var swapped = Final() with
        {
            Finalists = [MatchPlayDefinitionFactory.Finalist(First, 2), MatchPlayDefinitionFactory.Finalist(Second, 1)],
        };

        // Act
        var cleared = tournament.PrepareFinalists(swapped, 50);
        var seedsAfterClear = tournament.Finalists.Select(f => f.Seed).ToList();
        foreach (var finalist in swapped.Finalists)
        {
            tournament.PutFinalist(finalist).IsError.ShouldBeFalse();
        }

        // Assert
        cleared.ShouldBe(2);
        seedsAfterClear.ShouldBe([null, null]);
        tournament.Finalists.Select(f => f.Seed).ShouldBe([2, 1]);
        tournament.Finalists.Select(f => f.Id).ShouldBe(ids);
    }

    [Fact(DisplayName = "Removing finalists stays within the limit")]
    public void PrepareFinalists_ShouldStayWithinLimit_WhenFieldIsRemoved()
    {
        // Arrange
        var tournament = Saved(Final());

        // Act
        var first = tournament.PrepareFinalists(MatchPlayDefinition.Empty, 1);
        var second = tournament.PrepareFinalists(MatchPlayDefinition.Empty, 1);
        var third = tournament.PrepareFinalists(MatchPlayDefinition.Empty, 1);

        // Assert
        (first, second, third).ShouldBe((1, 1, 0));
        tournament.Finalists.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A large eliminator round is removed in small steps")]
    public void RemoveMatchPlayRows_ShouldStayWithinLimit_ForLargeEliminatorRound()
    {
        // Arrange
        var finalists = Enumerable.Range(0, 64).Select(_ => MatchPlayDefinitionFactory.Finalist()).ToList();
        var round = MatchPlayDefinitionFactory.Match(
            round: 64,
            advancingCount: 32,
            competitors: [.. finalists.Select((f, i) => MatchPlayDefinitionFactory.Competitor(f.BowlerId, won: i < 32))]);
        var tournament = Saved(new MatchPlayDefinition(finalists, [round]));

        // Act
        var steps = new List<int>();
        for (var removed = tournament.RemoveMatchPlayRows(50); removed > 0; removed = tournament.RemoveMatchPlayRows(50))
        {
            steps.Add(removed);
        }

        // Assert
        steps.ShouldAllBe(step => step <= 50);
        steps.Sum().ShouldBe(129); // 64 competitors, 64 scores and the match
        tournament.Matches.ShouldBeEmpty();
    }

    private static MatchPlayDefinition Final(
        bool secondWon = false, bool secondForfeited = false, string? reason = null)
        => MatchPlayDefinitionFactory.Create(
            finalists: [MatchPlayDefinitionFactory.Finalist(First, 1), MatchPlayDefinitionFactory.Finalist(Second, 2)],
            matches:
            [
                MatchPlayDefinitionFactory.Match(competitors:
                [
                    MatchPlayDefinitionFactory.Competitor(First, won: true),
                    MatchPlayDefinitionFactory.Competitor(Second, secondWon, secondForfeited, reason),
                ]),
            ]);

    private static Tournament Saved(MatchPlayDefinition definition)
    {
        var tournament = TournamentFactory.Create();

        foreach (var finalist in definition.Finalists)
        {
            tournament.PutFinalist(finalist).IsError.ShouldBeFalse();
        }

        foreach (var match in definition.Matches)
        {
            var matchId = tournament.AddMatch(match);
            matchId.IsError.ShouldBeFalse();

            foreach (var competitor in match.Competitors)
            {
                tournament.AddMatchCompetitor(matchId.Value, competitor).IsError.ShouldBeFalse();
            }
        }

        return tournament;
    }
}