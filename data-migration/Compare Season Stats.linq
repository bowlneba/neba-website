<Query Kind="Program">
  <NuGetReference>Ardalis.SmartEnum</NuGetReference>
  <Namespace>Ardalis.SmartEnum</Namespace>
  <Namespace>System.Net.Http</Namespace>
  <Namespace>System.Net.Http.Json</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

// Season stats, website against the management software (docs/architecture/stats-sources.md, #387). Writes no stats.
//
// Set Switch to the sources to test and run: it shows what switching them would change. Leave it empty to check the
// saved stats against today's sources. Set RegenerateTournamentId to work a season out again instead.
// Turn a flag on or off and change its Truth below in the same commit.
//
// The output can name bowlers ("Would stop" and "Placement Round" messages). Do not commit or paste it; in #387
// use bowler IDs only.

const int SeasonYear = 2026;
const string BaseUrl = "https://api.bowlneba.com/";

// Software id of a finished tournament: works its season out again instead of comparing. 0 compares.
const int RegenerateTournamentId = 0;

// What to test. Empty: only check the saved stats against today's sources.
static readonly StatFigure[] Switch = [];   // e.g. [StatFigure.Qualifying]

async Task Main()
{
    StatFigure.List.OrderBy(f => f.Value)
        .Select(f => new { f.Name, SourceOfTruth = f.Truth.ToString(), CanTest = f.Flag is not null, f.Note, Stats = string.Join(", ", f.Stats) })
        .Dump("Where each figure comes from");

    var untestable = Switch.Where(f => f.Flag is null).Select(f => f.Name).ToList();
    if (untestable.Count > 0)
    {
        $"Nothing to switch for: {string.Join(", ", untestable)}".Dump("Stopped");
        return;
    }

    using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
    http.DefaultRequestHeaders.Add("X-Api-Key", Util.GetPassword("neba.legacy.apikey"));

    if (RegenerateTournamentId != 0)
    {
        (await http.PostAsJsonAsync("legacy/tournaments/stats/update", new { tournamentId = RegenerateTournamentId }))
            .EnsureSuccessStatusCode();
        "Queued. A 'Season stats not regenerated' alert means it failed. Compare until StoredAsOf is later than now.".Dump();
        return;
    }

    var response = await http.PostAsJsonAsync("legacy/tournaments/stats/compare",
        new { seasonYear = SeasonYear, @switch = Switch.Select(f => f.Flag).ToArray() });
    response.EnsureSuccessStatusCode();
    var result = await response.Content.ReadFromJsonAsync<CompareResult>();

    // The list above is written by hand; production's flags are the fact.
    var live = result.Live.Split(", ").ToHashSet();
    StatFigure.List.Where(f => f.Flag is not null && (f.Truth != Truth.Software) != live.Contains(f.Flag))
        .Select(f => new { f.Name, ListSays = f.Truth.ToString(), FlagOnInProduction = live.Contains(f.Flag) })
        .ToList()
        .ForEach(row => row.Dump("WARNING: this list does not match production"));

    new { result.Identical, result.StoredAsOf, result.Live, result.Candidate }.Dump("Result");
    result.Stops.Dump("Would stop");
    ByFigure(result.StoredDifferences).Dump("Saved stats against today's sources");
    // With one source switched, it is the cause of every change.
    (Switch.Length == 1
        ? (object)result.SwitchDifferences.OrderBy(d => d.Figure).ToList()
        : ByFigure(result.SwitchDifferences)).Dump("What the switch would change");
    result.PlacementDifferences.Dump("Placement Round");
    result.CupAgainstSeriesPayouts.Dump("Cup earnings against Series payouts");
    result.SideCutRows.Dump("Side cut rows in the Software");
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
    bool Identical, DateTimeOffset? StoredAsOf, string Live, string Candidate,
    List<Difference> StoredDifferences, List<Difference> SwitchDifferences, List<string> Stops,
    List<string> PlacementDifferences, List<CupPayout> CupAgainstSeriesPayouts, int SideCutRows,
    List<int> UnmappedSoftwareBowlerIds);

public enum Truth { Website, Software, NotRead }

public sealed class StatFigure : SmartEnum<StatFigure>
{
    public static readonly StatFigure Tournaments = new("Tournaments, dates and type", 1, Truth.Software, "Tournaments",
        "", "EligibleTournaments", "TotalTournaments");
    public static readonly StatFigure Bowlers = new("Age and gender", 2, Truth.Software, "Bowlers",
        "", "IsSenior", "IsSuperSenior", "IsWoman", "IsYouth",
        "SeniorOfTheYearPoints", "SuperSeniorOfTheYearPoints", "WomanOfTheYearPoints", "YouthOfTheYearPoints");
    public static readonly StatFigure Qualifying = new("Qualifying", 3, Truth.Software, "Qualifying",
        "", "EligibleEntries", "TotalEntries", "TotalGames", "TotalPinfall", "FieldAverage", "QualifyingHighGame", "HighBlock");
    public static readonly StatFigure SinglesMatchPlay = new("Singles match play", 4, Truth.Software, "MatchPlay",
        "", "Finals", "MatchPlayWins", "MatchPlayLosses", "MatchPlayGames", "MatchPlayPinfall", "MatchPlayHighGame");
    public static readonly StatFigure SideCuts = new("Side cut points", 5, Truth.Software, "NoSideCuts",
        "Switching stops reading them", "BowlerOfTheYearPoints");
    public static readonly StatFigure PlacementRound = new("Series Placement Round", 6, Truth.Software, "PlacementPlay",
        "Uses website squad scores already when present");
    public static readonly StatFigure Membership = new("Membership and rookie", 7, Truth.Website, null,
        "Moved before #387", "IsMember", "IsRookie");
    public static readonly StatFigure Results = new("Place, prize money and points", 8, Truth.Website, null,
        "Moved before #387", "Cashes", "HighFinish", "AverageFinish", "TournamentWinnings");
    public static readonly StatFigure TeamMatchPlay = new("Team and round robin match play", 9, Truth.Software, null,
        "Website does not record it");
    public static readonly StatFigure Credits = new("Credits", 10, Truth.Software, null,
        "Website does not hold credits", "Credits");
    public static readonly StatFigure CupEarnings = new("Cup earnings", 11, Truth.Software, null,
        "Not yet shown to equal Series payouts", "CupEarnings");

    private StatFigure(string name, int value, Truth truth, string flag, string note, params string[] stats)
        : base(name, value) => (Truth, Flag, Note, Stats) = (truth, flag, note, stats);

    public Truth Truth { get; }
    public string Flag { get; }     // null: nothing to test
    public string Note { get; }
    public string[] Stats { get; }  // the difference names this source explains
}
