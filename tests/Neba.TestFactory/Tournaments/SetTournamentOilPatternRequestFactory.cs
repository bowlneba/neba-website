using Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;

namespace Neba.TestFactory.Tournaments;

public static class SetTournamentOilPatternRequestFactory
{
    public const string ValidTournamentId = "01000000000000000000000001";
    public const string ValidOilPatternId = "01000000000000000000000002";

    public static SetTournamentOilPatternRequest Create(
        string? id = null,
        string? oilPatternId = null,
        DateTimeOffset? revealDateTime = null)
        => new()
        {
            Id = id ?? ValidTournamentId,
            Pattern = new SetTournamentOilPatternInput
            {
                OilPatternId = oilPatternId ?? ValidOilPatternId,
                RevealDateTime = revealDateTime
            }
        };
}
