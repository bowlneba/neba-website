<Query Kind="Program">
  <Connection>
    <ID>e34b0eb3-dca3-44a7-a425-2099814c6c2d</ID>
    <NamingServiceVersion>3</NamingServiceVersion>
    <Persist>true</Persist>
    <Driver Assembly="(internal)" PublicKeyToken="no-strong-name">LINQPad.Drivers.EFCore.DynamicDriver</Driver>
    <AllowDateOnlyTimeOnly>true</AllowDateOnlyTimeOnly>
    <SqlSecurity>true</SqlSecurity>
    <Server>localhost</Server>
    <UserName>postgres</UserName>
    <DisplayName>neba-website (localhost)</DisplayName>
    <Database>bowlneba</Database>
    <DriverData>
      <EncryptSqlTraffic>True</EncryptSqlTraffic>
      <PreserveNumeric1>True</PreserveNumeric1>
      <EFProvider>Npgsql.EntityFrameworkCore.PostgreSQL</EFProvider>
      <ExtraCxOptions>Include Error Detail=true;</ExtraCxOptions>
      <Port>19630</Port>
    </DriverData>
  </Connection>
  <NuGetReference>Ulid</NuGetReference>
  <Namespace>Microsoft.EntityFrameworkCore</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

// One-time: loads the 2026 lineage figures into the website (docs/plans/tournament-lineage-statement.md, #316).
//
// Fill in Lineage and Donation for each row, run with Commit = false, add what the script asks for, and repeat
// until "Needs attention" is empty. Then set Commit = true, run it once, and set it back to false.
//
// Run after the deploy, the Registration Port, the squad score load and the Match Play Port. Run earlier, it counts
// too few entries.

// Loads 2026 lineage figures (#316). Safe to run again. Never touches a statement made on the website.
const bool Commit = false;

// Lineage = games x rate, BEFORE the donation comes off. Donation = null when there was none.
// Leave Lineage null to skip a row. Fill the last four only when the script asks.
// Paid = what the center was paid, also before the donation, only where it differs from Lineage. Not written.
record Row(int TournamentId, decimal Rate, decimal? Lineage, decimal? Donation = 50m,
    int? Entries = null, int? GamesPerSquad = null, int? FinalsGames = null, int? NotFinished = null, decimal? Paid = null);

static readonly Row[] Rows =
[
    new(1050, 3.50m, Lineage: 2751, Donation: null, Entries: 60 * 3, GamesPerSquad: 4, FinalsGames: 11 * 3 * 2),   // Grog Monster Sports Trios
    new(1051, 3.50m, Lineage: 2485, Donation: null, Entries: 71 * 2, GamesPerSquad: 5, FinalsGames: 0),   // East Coast Sports Investors Doubles
    new(1052, 3.00m, Lineage: 3342, Donation: 50, Entries: 204, GamesPerSquad: 5, FinalsGames: 47 * 2),   // Bowl Winkles Pro Shop Open
    new(1053, 4.00m, Lineage: 3128, Donation: 50, Entries: 144, GamesPerSquad: 5, FinalsGames: 31 * 2),   // Lia Cars Singles Open
    new(1054, 4.00m, Lineage: 1028, Donation: 50, Entries: 47, GamesPerSquad: 5, FinalsGames: 11 * 2, Paid: 1004),   // JoPo Grips Special Cuts (TD sheet had 16 match play games, not 22)
    new(1055, 4.00m, Lineage: 3552, Donation: 50, Entries: 162, GamesPerSquad: 5, FinalsGames: 39 * 2, Paid: 3584),   // KR Strikeforce Non-Champions
    new(1056, 2.75m, Lineage: 2675.75m, Donation: 50, Entries: 179, GamesPerSquad: 5, FinalsGames: 39 * 2),   // Buddies Pro Shop Open
    new(1057, 3.00m, Lineage: 2649, Donation: 50, Entries: 161, GamesPerSquad: 5, FinalsGames: 39 * 2, Paid: 2673),   // Major Bowling Singles Open
    new(1058, 4.00m, Lineage: 2096, Donation: null, Entries: 48 * 2, GamesPerSquad: 5, FinalsGames: 11 * 2 * 2),   // Turbo Grips Over/Under 50 Doubles
    new(1059, 4.00m, Lineage: 2728, Donation: 50, Entries: 124, GamesPerSquad: 5, FinalsGames: 31 * 2),   // Better Bowling Concepts Singles
    new(1060, 3.00m, Lineage: 2649, Donation: 50, Entries: 161, GamesPerSquad: 5, FinalsGames: 39 * 2, Paid: 2673),   // Rip Callahan Memorial Singles Open
    new(1061, 3.00m, Lineage: 1908, Donation: null, Entries: 72 * 2, GamesPerSquad: 4, FinalsGames: 15 * 2 * 2),   // Ace Mitchell Doubles
    new(1062, 3.00m, Lineage: 1854, Donation: 50, Entries: 139, GamesPerSquad: 4, FinalsGames: 31 * 2),   // Yankee Lanes (Keene) Singles
    new(1063, 3.50m, Lineage: 2894.5m, Donation: 50, Entries: 153, GamesPerSquad: 5, FinalsGames: 31 * 2),   // Tournament Sense Open
    new(1064, 3.50m, Lineage: 2425.50m, Donation: 50, Entries: 127, NotFinished: 4, GamesPerSquad: 5, FinalsGames: 31 * 2, Paid: 2453.50m),   // Dexter Bowling Singles
    new(1070, 3.75m, Lineage: 506.25m, Donation: null, Entries: 25, GamesPerSquad: 5, FinalsGames: 5 * 2),   // Old Mountain Lanes Special Cuts
    new(1065, 3.75m, Lineage: 1642.50m, Donation: 50, Entries: 33 * 5, GamesPerSquad: 12, FinalsGames: 42, Paid: 1657.50m),   // I AM Bowling Baker Event
    new(1066, 3.00m, Lineage: 2256, Donation: 50, Entries: 138, GamesPerSquad: 5, FinalsGames: 31 * 2),   // Yankee Lanes (Manchester) Singles
    new(1067, 3.00m, Lineage: 2331, Donation: null, Entries: 143, GamesPerSquad: 5, FinalsGames: 31 * 2),   // Many Stylessssss of Bowling Non-Champions
    new(1068, 3.00m, Lineage: 1050, Donation: 50, Entries: 58, GamesPerSquad: 5, FinalsGames: 15 * 2 * 2),   // Storm Bowling Tournament of Champions
    new(1069, 4.00m, Lineage: 2260, Donation: 50, Entries: 92, GamesPerSquad: 5, FinalsGames: 21 * 5),   // Cambridge Credit Counseling Invitational
];

const int Baker = 500;

// Public because the data context creates lazy-loading proxies, which must be able to subclass it.
public class Facts
{
    public string DomainId { get; set; }
    public string Name { get; set; }
    public int TournamentType { get; set; }
    public int? GamesPerSquad { get; set; }
    public int Entries { get; set; }          // one for each bowler in each squad
    public int BakerTeams { get; set; }       // five to a team, rounded up squad by squad
    public int ScoredGames { get; set; }
    public int FinalsGames { get; set; }
    public bool MadeOnWebsite { get; set; }
}

void Main()
{
    (Commit ? "COMMIT" : "DRY RUN - nothing will be written").Dump("Mode");

    var ready = new List<(Row Row, Facts Facts, int Entries, int PerSquad, int NotFinished,
        int Qualifying, int Finals, int Total)>();
    var problems = new List<object>();
    var skipped = new List<int>();

    foreach (var row in Rows)
    {
        if (row.Lineage is not { } lineage) { skipped.Add(row.TournamentId); continue; }

        var facts = Read(row.TournamentId);
        void Problem(string text) => problems.Add(new { row.TournamentId, Name = facts?.Name, Problem = text });

        if (facts is null) { Problem("No website tournament has this TournamentId."); continue; }
        if (facts.MadeOnWebsite) { Problem("A statement was made on the website. Left alone."); continue; }

        var exact = lineage / row.Rate;
        if (exact != decimal.Truncate(exact))
        {
            Problem($"lineage / rate = {exact:0.###} games, not a whole number. Check Lineage and Rate.");
            continue;
        }

        var total = (int)exact;
        var entries = row.Entries ?? (facts.Entries > 0 ? facts.Entries : null);
        var perSquad = row.GamesPerSquad ?? facts.GamesPerSquad;
        // Team match play is not on the website, so nothing found there means unknown, not zero.
        var finals = row.FinalsGames ?? (facts.FinalsGames > 0 ? facts.FinalsGames : null);

        if (entries is null || perSquad is null || finals is null)
        {
            Problem($"Enter {(entries is null ? "Entries " : "")}{(perSquad is null ? "GamesPerSquad " : "")}"
                + $"{(finals is null ? "FinalsGames " : "")}(total is {total} games).");
            continue;
        }

        // A typed Entries cannot be split by squad, so it rounds up once.
        var units = facts.TournamentType != Baker ? entries.Value
            : row.Entries is null ? facts.BakerTeams
            : (int)Math.Ceiling(entries.Value / 5m);
        var qualifying = total - finals.Value;
        if (qualifying < 0)
        {
            Problem($"Finals games ({finals}) are more than the total ({total}). Check Lineage, Rate or FinalsGames.");
            continue;
        }

        var notFinished = (units * perSquad.Value) - qualifying;
        var math = $"{units} x {perSquad} - {qualifying} qualifying ({total} total - {finals} finals) = {notFinished}";

        if (notFinished < 0)
        {
            Problem($"More games in the lineage than entries allow: {math}. Fix Entries, GamesPerSquad or FinalsGames.");
            continue;
        }

        if (notFinished != (row.NotFinished ?? 0))
        {
            Problem($"Games not finished: {math}. If that is right set NotFinished: {notFinished}. "
                + $"If not, fix Entries, GamesPerSquad or FinalsGames. Website has {facts.ScoredGames} scored games.");
            continue;
        }

        ready.Add((row, facts, entries.Value, perSquad.Value, notFinished, qualifying, finals.Value, total));
    }

    ready.Select(r => new
    {
        r.Row.TournamentId, r.Facts.Name, r.Entries, r.PerSquad, r.NotFinished, r.Qualifying, r.Finals, r.Total,
        r.Row.Rate, r.Row.Lineage, r.Row.Donation,
        // For information: a difference here means the website's scores disagree with the lineage entered.
        r.Facts.ScoredGames
    }).Dump("Ready to write");
    problems.Dump("Needs attention (not written)");
    skipped.Dump("Skipped: no Lineage amount");
    Rows.Where(r => r.Paid is not null)
        // Positive is overpaid, negative is underpaid.
        .Select(r => new { r.TournamentId, r.Lineage, r.Paid, PaidLessLineage = r.Paid - r.Lineage })
        .Dump("Paid differs from lineage (not written)");

    if (!Commit) { return; }

    using var transaction = Database.BeginTransaction();
    var now = DateTimeOffset.UtcNow;

    foreach (var r in ready)
    {
        Database.ExecuteSql($@"
            insert into app.tournament_lineages (domain_id, tournament_id, lineage_rate, trophy_donation,
                official_entries, official_games_per_squad, official_games_not_finished, official_qualifying_games,
                official_finals_games, official_total_games, official_rate, official_trophy_donation,
                official_includes_projection, official_made_at_utc, typed_finals_games)
            values ({Ulid.NewUlid().ToString()}, {r.Facts.DomainId}, {r.Row.Rate}, {r.Row.Donation},
                {r.Entries}, {r.PerSquad}, {r.NotFinished}, {r.Qualifying},
                {r.Finals}, {r.Total}, {r.Row.Rate}, {r.Row.Donation}, false, {now},
                {(r.Facts.FinalsGames == 0 ? r.Finals : (int?)null)})
            on conflict (tournament_id) do update set
                lineage_rate = excluded.lineage_rate, trophy_donation = excluded.trophy_donation,
                official_entries = excluded.official_entries,
                official_games_per_squad = excluded.official_games_per_squad,
                official_games_not_finished = excluded.official_games_not_finished,
                official_qualifying_games = excluded.official_qualifying_games,
                official_finals_games = excluded.official_finals_games,
                official_total_games = excluded.official_total_games, official_rate = excluded.official_rate,
                official_trophy_donation = excluded.official_trophy_donation,
                official_includes_projection = false, official_made_at_utc = excluded.official_made_at_utc,
                typed_finals_games = excluded.typed_finals_games
            where app.tournament_lineages.official_artifact_id is null");
    }

    transaction.Commit();
    $"{ready.Count} written".Dump();
}

Facts Read(int tournamentId) => Database.SqlQuery<Facts>($@"
    select t.domain_id as ""DomainId"", t.name as ""Name"", t.tournament_type as ""TournamentType"",
        t.games_per_squad::int as ""GamesPerSquad"",
        -- Paid or scored, one for each bowler in each squad, as the website counts them.
        (select count(*) from (
            select s.id, c.bowler_id from app.squads s
                join app.squad_scores c on c.squad_id = s.domain_id
                where s.tournament_id = t.id and c.game_number > 0
            union
            select s.id, r.bowler_id from app.squads s
                join app.registrations r on r.squad_id = s.domain_id
                where s.tournament_id = t.id and r.status = 1) as e)::int as ""Entries"",
        (select coalesce(sum(ceil(paid / 5.0)), 0) from (
            select count(*) as paid from app.squads s
                join app.registrations r on r.squad_id = s.domain_id
                where s.tournament_id = t.id and r.status = 1
                group by s.id) as b)::int as ""BakerTeams"",
        (select count(*) from app.squads s join app.squad_scores c on c.squad_id = s.domain_id
            where s.tournament_id = t.id and c.game_number > 0)::int as ""ScoredGames"",
        (select count(*) from app.matches m
            join app.match_competitors mc on mc.match_id = m.id
            join app.match_game_scores g on g.match_competitor_id = mc.id
            where m.tournament_id = t.id)::int as ""FinalsGames"",
        exists (select 1 from app.tournament_lineages l
            where l.tournament_id = t.domain_id and l.official_artifact_id is not null) as ""MadeOnWebsite""
    from app.tournaments t
    where t.id = {tournamentId}").ToList().SingleOrDefault();
