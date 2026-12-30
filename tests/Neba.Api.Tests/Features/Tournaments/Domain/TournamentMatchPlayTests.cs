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

    [Theory(DisplayName = "A tie breaker score is carried while the same bowlers are tied")]
    [InlineData(25, TestDisplayName = "Both entered")]
    [InlineData(null, TestDisplayName = "One entered")]
    public void CheckMatchPlay_ShouldCarryTieBreakerScore_WhenStillTied(int? secondScore)
    {
        // Arrange
        var tournament = Saved(Tied(30, secondScore));

        // Act
        var result = tournament.CheckMatchPlay(Tied());

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Matches[0].Competitors.Select(c => c.TieBreakerScore).ShouldBe([30, secondScore]);
    }

    [Theory(DisplayName = "A tie breaker score is dropped when its tie is not there any more")]
    [InlineData("untied", TestDisplayName = "No longer tied")]
    [InlineData("gone", TestDisplayName = "Match gone")]
    [InlineData("group", TestDisplayName = "Tied bowlers changed")]
    [InlineData("side", TestDisplayName = "Bracket side changed")]
    public void CheckMatchPlay_ShouldDropTieBreakerScore_WhenTieChanged(string change)
    {
        // Arrange
        var tournament = Saved(Tied(30, 25));
        var next = Tied();
        var match = next.Matches[0];
        var third = MatchPlayDefinitionFactory.Finalist(seed: 3);
        var changed = change switch
        {
            "untied" => Untied(),
            "gone" => next with { Matches = [match with { Round = 4 }] },
            "side" => next with { Matches = [match with { BracketSide = MatchBracketSide.Losers }] },
            _ => new MatchPlayDefinition(
                [.. next.Finalists, third],
                [match with { Competitors = [.. match.Competitors, MatchPlayDefinitionFactory.Competitor(third.BowlerId)] }]),
        };

        // Act
        var result = tournament.CheckMatchPlay(changed);

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Matches[0].Competitors.ShouldAllBe(c => c.TieBreakerScore == null);
    }

    [Fact(DisplayName = "A tie breaker score of zero is accepted")]
    public void CheckMatchPlay_ShouldAcceptTieBreakerScore_WhenZero()
    {
        // Arrange
        var tournament = TournamentFactory.Create();

        // Act
        var result = tournament.CheckMatchPlay(Tied(25, 0));

        // Assert
        result.IsError.ShouldBeFalse();
        result.Value.Matches[0].Competitors.Select(c => c.TieBreakerScore).ShouldBe([25, 0]);
    }

    [Fact(DisplayName = "A tie is new again when its bracket side changes")]
    public void FindNewTies_ShouldReturnTie_WhenBracketSideChanges()
    {
        // Arrange
        var tournament = Saved(Tied());
        var next = Tied();

        // Act
        var ties = tournament.FindNewTies(next with { Matches = [next.Matches[0] with { BracketSide = MatchBracketSide.Losers }] });

        // Assert
        ties.ShouldHaveSingleItem().BracketSide.ShouldBe(MatchBracketSide.Losers.Value);
    }

    [Fact(DisplayName = "A tie a stored match lacks a score for is found only on its side and round")]
    public void FindUnscoredTie_ShouldReturnNull_WhenSideOrRoundDiffers()
    {
        // Arrange
        var tournament = Saved(Tied());

        // Act
        var otherRound = tournament.FindUnscoredTie(new TiedMatch(null, 4, [First, Second]));
        var otherSide = tournament.FindUnscoredTie(
            new TiedMatch(MatchBracketSide.Losers.Value, MatchPlayDefinitionFactory.ValidRound, [First, Second]));

        // Assert
        otherRound.ShouldBeNull();
        otherSide.ShouldBeNull();
    }

    [Fact(DisplayName = "A tie the stored matches lack is new")]
    public void FindNewTies_ShouldReturnTie_WhenNotStored()
    {
        // Arrange
        var tournament = Saved(Untied());

        // Act
        var ties = tournament.FindNewTies(Tied());

        // Assert
        var tie = ties.ShouldHaveSingleItem();
        tie.BracketSide.ShouldBeNull();
        tie.Round.ShouldBe(MatchPlayDefinitionFactory.ValidRound);
        tie.BowlerIds.ShouldBe([First, Second], ignoreOrder: true);
    }

    [Theory(DisplayName = "A tie already stored or already scored is not new")]
    [InlineData(true, TestDisplayName = "Stored")]
    [InlineData(false, TestDisplayName = "Scored")]
    public void FindNewTies_ShouldReturnNothing_WhenStoredOrScored(bool stored)
    {
        // Arrange
        var tournament = Saved(stored ? Tied() : Untied());

        // Act
        var ties = tournament.FindNewTies(stored ? Tied() : Tied(30, 25));

        // Assert
        ties.ShouldBeEmpty();
    }

    [Fact(DisplayName = "A tie is new again when the tied bowlers change")]
    public void FindNewTies_ShouldReturnTie_WhenTiedBowlersChange()
    {
        // Arrange
        var tournament = Saved(Tied());
        var next = Tied();
        var third = MatchPlayDefinitionFactory.Finalist(seed: 3);
        var changed = new MatchPlayDefinition(
            [.. next.Finalists, third],
            [next.Matches[0] with { Competitors = [.. next.Matches[0].Competitors, MatchPlayDefinitionFactory.Competitor(third.BowlerId)] }]);

        // Act
        var ties = tournament.FindNewTies(changed);

        // Assert
        ties.ShouldHaveSingleItem().BowlerIds.Length.ShouldBe(3);
    }

    [Theory(DisplayName = "A tie is unscored while any tied bowler lacks a score")]
    [InlineData(null, null, TestDisplayName = "None entered")]
    [InlineData(30, null, TestDisplayName = "One entered")]
    public void FindUnscoredTie_ShouldReturnMatch_WhenAScoreIsMissing(int? firstScore, int? secondScore)
    {
        // Arrange
        var tournament = Saved(Tied(firstScore, secondScore));

        // Act
        var match = tournament.FindUnscoredTie(new TiedMatch(null, MatchPlayDefinitionFactory.ValidRound, [First, Second]));

        // Assert
        match.ShouldNotBeNull().Competitors.Count.ShouldBe(2);
    }

    [Theory(DisplayName = "No unscored tie once it is scored, untied or the tied bowlers changed")]
    [InlineData("scored", TestDisplayName = "All entered")]
    [InlineData("untied", TestDisplayName = "No longer tied")]
    [InlineData("group", TestDisplayName = "Tied bowlers changed")]
    public void FindUnscoredTie_ShouldReturnNull_WhenTieIsGone(string change)
    {
        // Arrange
        var tournament = Saved(change switch
        {
            "scored" => Tied(30, 25),
            "untied" => Untied(),
            _ => Tied(),
        });
        BowlerId[] bowlers = change == "group" ? [First, BowlerId.New()] : [First, Second];

        // Act
        var match = tournament.FindUnscoredTie(new TiedMatch(null, MatchPlayDefinitionFactory.ValidRound, bowlers));

        // Assert
        match.ShouldBeNull();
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

    // Both bowl the factory's default score, so the final is tied.
    private static MatchPlayDefinition Tied(int? firstTieBreaker = null, int? secondTieBreaker = null)
        => MatchPlayDefinitionFactory.Create(
            finalists: [MatchPlayDefinitionFactory.Finalist(First, 1), MatchPlayDefinitionFactory.Finalist(Second, 2)],
            matches:
            [
                MatchPlayDefinitionFactory.Match(competitors:
                [
                    MatchPlayDefinitionFactory.Competitor(First, won: true, tieBreakerScore: firstTieBreaker),
                    MatchPlayDefinitionFactory.Competitor(Second, tieBreakerScore: secondTieBreaker),
                ]),
            ]);

    private static MatchPlayDefinition Untied()
    {
        var tied = Tied();
        var match = tied.Matches[0];
        var loser = match.Competitors[1] with { Scores = [new(1, Second, MatchPlayDefinitionFactory.ValidLosingScore)] };

        return tied with { Matches = [match with { Competitors = [match.Competitors[0], loser] }] };
    }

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