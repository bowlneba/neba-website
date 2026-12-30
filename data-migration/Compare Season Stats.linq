<Query Kind="Program">
  <NuGetReference>Ardalis.SmartEnum</NuGetReference>
  <Namespace>Ardalis.SmartEnum</Namespace>
  <Namespace>System.Net.Http</Namespace>
  <Namespace>System.Net.Http.Json</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

// Saved season stats against what the season works out to now (docs/architecture/stats-sources.md, #387). Writes
// no stats. Set RegenerateTournamentId to work a season out again instead.
//
// The output can name bowlers ("Would stop" and "Placement Round" messages). Do not commit or paste it; in #387
// use bowler IDs only.

const int SeasonYear = 2026;
const string BaseUrl = "https://api.bowlneba.com/";

// Software id of a finished tournament: works its season out again instead of comparing. 0 compares.
const int RegenerateTournamentId = 0;

async Task Main()
{
    StatFigure.List.OrderBy(f => f.Value)
        .Select(f => new { f.Name, Source = f.Source, Stats = string.Join(", ", f.Stats) })
        .Dump("Where each figure comes from");

    using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
    http.DefaultRequestHeaders.Add("X-Api-Key", Util.GetPassword("neba.legacy.apikey"));

    if (RegenerateTournamentId != 0)
    {
        (await http.PostAsJsonAsync("legacy/tournaments/stats/update", new { tournamentId = RegenerateTournamentId }))
            .EnsureSuccessStatusCode();
        "Queued. A 'Season stats not regenerated' alert means it failed. Compare until StoredAsOf is later than now.".Dump();
        return;
    }

    var response = await http.PostAsJsonAsync("legacy/tournaments/stats/compare", new { seasonYear = SeasonYear });
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<CompareResult>();

    new { result.Identical, result.StoredAsOf }.Dump("Result");
    result.Stops.Dump("Would stop");
    ByFigure(result.StoredDifferences).Dump("Saved stats against the season worked out now");
    result.PlacementDifferences.Dump("Placement Round");
    result.CupAgainstSeriesPayouts.Dump("Cup earnings against Series payouts");
    result.UnmappedSoftwareBowlerIds.Dump("Software bowlers the website does not have (left out above)");
}

static object ByFigure(IEnumerable<Difference> differences)
    => differences
        .GroupBy(d => StatFigure.List.FirstOrDefault(f => f.Stats.Contains(d.Figure))?.Name ?? "Other")
        .Select(g => new { Source = g.Key, Count = g.Count(), Differences = g.OrderBy(d => d.Figure).ToList() })
        .ToList();

public record Difference(string BowlerId, string Figure, string Before, string After);
public record CupPayout(string BowlerId, decimal CupEarnings, decimal SeriesPayouts);
public record CompareResult(
    bool Identical, DateTimeOffset? StoredAsOf, List<Difference> StoredDifferences, List<string> Stops,
    List<string> PlacementDifferences, List<CupPayout> CupAgainstSeriesPayouts, List<int> UnmappedSoftwareBowlerIds);

public sealed class StatFigure : SmartEnum<StatFigure>
{
    public static readonly StatFigure Tournaments = new("Tournaments, dates and type", 1, "Website",
        "EligibleTournaments", "TotalTournaments");
    public static readonly StatFigure Bowlers = new("Age and gender", 2, "Website",
        "IsSenior", "IsSuperSenior", "IsWoman", "IsYouth",
        "SeniorOfTheYearPoints", "SuperSeniorOfTheYearPoints", "WomanOfTheYearPoints", "YouthOfTheYearPoints");
    public static readonly StatFigure Qualifying = new("Qualifying", 3, "Website; Software for Baker",
        "EligibleEntries", "TotalEntries", "TotalGames", "TotalPinfall", "FieldAverage", "QualifyingHighGame", "HighBlock");
    public static readonly StatFigure SinglesMatchPlay = new("Singles match play", 4, "Website",
        "Finals", "MatchPlayWins", "MatchPlayLosses", "MatchPlayGames", "MatchPlayPinfall", "MatchPlayHighGame");
    public static readonly StatFigure Membership = new("Membership and rookie", 5, "Website", "IsMember", "IsRookie");
    public static readonly StatFigure Results = new("Place, prize money and points", 6, "Website",
        "Cashes", "HighFinish", "AverageFinish", "TournamentWinnings", "BowlerOfTheYearPoints");
    public static readonly StatFigure TeamMatchPlay = new("Team and round robin match play", 7, "Software");
    public static readonly StatFigure Credits = new("Credits", 8, "Software", "Credits");
    public static readonly StatFigure CupEarnings = new("Cup earnings", 9, "Software", "CupEarnings");

    private StatFigure(string name, int value, string source, params string[] stats)
        : base(name, value) => (Source, Stats) = (source, stats);

    public string Source { get; }
    public string[] Stats { get; }  // the difference names this source explains
}
