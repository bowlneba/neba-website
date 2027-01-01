using Neba.Website.Server.Tournaments.Schedule;

namespace Neba.TestFactory.Tournaments;

public static class SeasonTournamentSidePrizeFundViewModelFactory
{
    public const string ValidName = "Youth Prize Fund";
    public const decimal ValidTotal = 1300m;

    public static SeasonTournamentSidePrizeFundViewModel Create(
        string? name = null, decimal? total = null, IReadOnlyList<string>? sponsorNames = null)
        => new(name ?? ValidName, total ?? ValidTotal, sponsorNames ?? []);
}