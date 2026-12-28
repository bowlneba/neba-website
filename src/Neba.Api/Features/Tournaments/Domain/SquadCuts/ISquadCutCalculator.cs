namespace Neba.Api.Features.Tournaments.Domain.SquadCuts;

internal interface ISquadCutCalculator
{
    /// <summary>Ranks each squad and applies its squad cut.</summary>
    /// <param name="squads">In bowling order: a later squad notes who advanced from an earlier one.</param>
    /// <param name="gamesPerSquad">Null takes the most games anyone in the squad has.</param>
    /// <param name="cutRatio">Entries for each spot; null for no cut.</param>
    IReadOnlyList<SquadStandings> Calculate(
        IReadOnlyList<SquadField> squads, short? gamesPerSquad, decimal? cutRatio);
}