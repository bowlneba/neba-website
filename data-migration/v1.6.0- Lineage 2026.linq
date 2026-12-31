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
record Row(int LegacyId, decimal Rate, decimal? Lineage, decimal? Donation = 50m,
    int? Entries = null, int? GamesPerSquad = null, int? FinalsGames = null, int? NotFinished = null);

static readonly Row[] Rows =
[
    new(1050, 3.50m, Lineage: null),   // Grog Monster Sports Trios
    new(1051, 3.50m, Lineage: null),   // East Coast Sports Investors Doubles
    new(1052, 3.00m, Lineage: null),   // Bowl Winkles Pro Shop Open
    new(1053, 4.00m, Lineage: null),   // Lia Cars Singles Open
    new(1054, 4.00m, Lineage: null),   // JoPo Grips Special Cuts
    new(1055, 4.00m, Lineage: null),   // KR Strikeforce Non-Champions
    new(1056, 2.75m, Lineage: null),   // Buddies Pro Shop Open
    new(1057, 3.00m, Lineage: null),   // Major Bowling Singles Open
    new(1058, 4.00m, Lineage: null),   // Turbo Grips Over/Under 50 Doubles
    new(1059, 4.00m, Lineage: null),   // Better Bowling Concepts Singles
    new(1060, 3.00m, Lineage: null),   // Rip Callahan Memorial Singles Open
    new(1061, 3.00m, Lineage: null),   // Ace Mitchell Doubles
    new(1062, 3.00m, Lineage: null),   // Yankee Lanes (Keene) Singles
    new(1063, 3.50m, Lineage: null),   // Tournament Sense Open
    new(1064, 3.50m, Lineage: null),   // Dexter Bowling Singles
    new(1070, 3.75m, Lineage: null),   // Old Mountain Lanes Special Cuts
    new(1065, 3.75m, Lineage: null),   // I AM Bowling Baker Event
    new(1066, 3.00m, Lineage: null),   // Yankee Lanes (Manchester) Singles
    new(1067, 3.00m, Lineage: null),   // Many Stylessssss of Bowling Non-Champions
    new(1068, 3.00m, Lineage: null),   // Storm Bowling Tournament of Champions
    new(1069, 4.00m, Lineage: null),   // Cambridge Credit Counseling Invitational
];

const int Baker = 500;

class Facts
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
        if (row.Lineage is not { } lineage) { skipped.Add(row.LegacyId); continue; }

        var facts = Read(row.LegacyId);
        void Problem(string text) => problems.Add(new { row.LegacyId, Name = facts?.Name, Problem = text });

        if (facts is null) { Problem("No website tournament has this LegacyId."); continue; }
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
        r.Row.LegacyId, r.Facts.Name, r.Entries, r.PerSquad, r.NotFinished, r.Qualifying, r.Finals, r.Total,
        r.Row.Rate, r.Row.Lineage, r.Row.Donation,
        // For information: a difference here means the website's scores disagree with the lineage entered.
        r.Facts.ScoredGames
    }).Dump("Ready to write");
    problems.Dump("Needs attention (not written)");
    skipped.Dump("Skipped: no Lineage amount");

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

Facts Read(int legacyId) => Database.SqlQuery<Facts>($@"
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
    where t.legacy_id = {legacyId}").ToList().SingleOrDefault();
