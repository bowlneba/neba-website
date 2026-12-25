namespace Neba.Api.Features.Tournaments.Domain;

/// <summary>The side cuts each tournament type starts with.</summary>
internal static class StartingSideCuts
{
    public const int Ratio = 7;
    public const string Women = "Women";
    public const string SuperSenior = "Super Senior";
    public const string Senior = "Senior";

    public static IReadOnlyList<(string Name, int Priority)> For(TournamentType type)
    {
        ArgumentNullException.ThrowIfNull(type);

        if (type == TournamentType.Singles || type == TournamentType.NonChampions
            || type == TournamentType.TournamentOfChampions)
        {
            return [(Women, 1), (SuperSenior, 2), (Senior, 3)];
        }

        if (type == TournamentType.Masters || type == TournamentType.Invitational)
        {
            return [(Women, 1), (SuperSenior, 1), (Senior, 1)];
        }

        if (type == TournamentType.Senior || type == TournamentType.SeniorAndWomen)
        {
            return [(Women, 1), (SuperSenior, 2)];
        }

        return type == TournamentType.Women ? [(SuperSenior, 1), (Senior, 2)] : [];
    }

    // A name with no defined, active side cut is left out. The caller logs it.
    public static IReadOnlyCollection<TournamentSideCutSetting> Resolve(
        TournamentType type, IReadOnlyCollection<SideCut> defined)
        =>
        [
            .. from starting in For(type)
               join sideCut in defined.Where(sideCut => sideCut.Active) on starting.Name equals sideCut.Name
               select new TournamentSideCutSetting(sideCut.Id, starting.Priority, Ratio)
        ];
}
