<Query Kind="Program">
  <Connection>
    <ID>1fc48aec-40be-4c6b-a8e7-a5b7f0248ee4</ID>
    <NamingServiceVersion>3</NamingServiceVersion>
    <Persist>true</Persist>
    <Driver Assembly="(internal)" PublicKeyToken="no-strong-name">LINQPad.Drivers.EFCore.DynamicDriver</Driver>
    <AllowDateOnlyTimeOnly>true</AllowDateOnlyTimeOnly>
    <SqlSecurity>true</SqlSecurity>
    <UserName>nebaadmin</UserName>
    <Database>bowlneba</Database>
    <Server>postgres-j7jlg5nmk67ym.postgres.database.azure.com</Server>
    <DisplayName>neba-website</DisplayName>
    <IsProduction>true</IsProduction>
    <DriverData>
      <EncryptSqlTraffic>True</EncryptSqlTraffic>
      <MapSQLiteDecimals>true</MapSQLiteDecimals>
      <PreserveNumeric1>True</PreserveNumeric1>
      <EFProvider>Npgsql.EntityFrameworkCore.PostgreSQL</EFProvider>
    </DriverData>
  </Connection>
  <NuGetReference>Microsoft.Data.SqlClient</NuGetReference>
  <Namespace>Microsoft.Data.SqlClient</Namespace>
  <Namespace>System.Net.Http</Namespace>
  <Namespace>System.Net.Http.Json</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

// Fixes the bowler season stat rows affected by match-play-fixes.sql. Run after those blocks.
//
// 2019-2025: these seasons were loaded from the legacy reports and cannot be rebuilt by the website. For each
// affected bowler, the match play columns, total games, total pinfall and finals are worked out before and
// after the fixes. A column is written only if the stored value equals the "before" figure.
// 2026: the website rebuilds the whole season from the Software. It works although the season is complete.
// Every row that changed is shown.
// Last: compares each season's high average award with the leader after the fixes. Nothing reassigns awards.
//
// Commit = false writes nothing and posts nothing. Safe to run again.
// Point the saved connection and BaseUrl at the same environment.

const bool Commit = true;
const string BaseUrl = "https://api.bowlneba.com/";

// Tournaments in the 2026 season that match-play-fixes.sql changed.
static readonly int[] RebuildTournaments = [167];

// (season, bowler) domain ids => total games and pinfall after the fixes, for the high average check.
readonly Dictionary<(string Season, string Bowler), (int Games, int Pinfall)> corrected = new();

// Stats rows the 2022 report counted twice (tournament 78, round 32). Not part of match-play-fixes.sql: the
// Software has each once, but the website's stored figures include a second copy. Counting it in "before"
// lets those bowlers' rows be corrected too.
static readonly int[] CountedTwice = [22902, 22909, 22910];

// Stats row id => the row as it was before match-play-fixes.sql. Only fixes that can change season stats:
// round-only fixes (tournaments 71, 76, 112) do not.
static readonly Dictionary<int, Func<MatchRow, MatchRow>> Undo = new()
{
	[1741] = r => r with { BowlerId = 1642 },
	[2913] = r => r with { Winner = true },
	[4332] = r => r with { Winner = false },
	[4335] = r => r with { BowlerId = 3601 },
	[6843] = r => r.WithScore(112),
	[6874] = r => r.WithScore(177),
	[6876] = r => r with { Winner = true },
	[7152] = r => r with { Winner = true },
	[7467] = r => r.WithScore(245),
	[8264] = r => r.WithScore(201),
	[11364] = r => r with { Winner = false },
	[11845] = r => r with { Winner = true },
	[12768] = r => r.WithScore(238),
	[13630] = r => r.WithScore(172),
	[13645] = r => r.WithScore(143),
	[14747] = r => r with { Winner = true },
	[15740] = r => r with { BowlerId = 2758 },
	[19690] = r => r.WithScore(226),
	[19709] = r => r with { BowlerId = 2000 },
	[19754] = r => r with { Winner = false },
	[20827] = r => r.WithScore(215),
	[22393] = r => r.WithScore(178),
	[22406] = r => r with { BowlerId = 3601 },
	[22439] = r => r.WithScore(160),
	[22935] = r => r.WithScore(192),
	[22944] = r => r.WithScore(177),
	[23232] = r => r with { BowlerId = 2000 },
	[24097] = r => r.WithScore(189),
	[26203] = r => r with { Winner = false },
	[26204] = r => r with { Winner = true },
	[26533] = r => r.WithScore(248),
	[27857] = r => r.WithScore(193),
	[29043] = r => r with { Winner = false },
	[29554] = r => r.WithScore(235),
	[31970] = r => r.WithScore(255),
	[31971] = r => r.WithScore(265),
	[33906] = r => r.WithScore(268),
	[33907] = r => r.WithScore(236),
	[34409] = r => r.WithScore(192),
	[35864] = r => r.WithScore(189),
	[37901] = r => r.WithScore(237),
	[37916] = r => r.WithScore(194) with { Winner = false },
	[37917] = r => r.WithScore(279) with { Winner = true },
	[37925] = r => r.WithScore(227),
};

async Task Main()
{
	throw new InvalidOperationException("This has already been run in production");
	
	(Commit ? "COMMIT" : "DRY RUN - nothing will be written or posted.").Dump("Mode");

	var matchRows = (await QuerySoftwareDatabaseAsync("""
		select s.Id, s.TournamentId, s.BowlerId, m.Score, m.Games, m.HighGame, m.Winner
		from dbo.Stats s
		join dbo.Stats_MatchPlayStats m on m.Id = s.Id
		""")).AsEnumerable()
		.Select(r => new MatchRow(r.Field<int>("Id"), r.Field<int>("TournamentId"), r.Field<int>("BowlerId"),
			r.Field<int>("Score"), r.Field<int>("Games"), r.Field<int>("HighGame"), r.Field<bool>("Winner")))
		.ToList();

	var missing = Undo.Keys.Except(matchRows.Select(r => r.Id)).ToList();
	if (missing.Count > 0)
	{
		missing.Dump("Stopped: corrected rows not found in the Software");
		return;
	}

	var qualifying = (await QuerySoftwareDatabaseAsync("""
		select s.TournamentId, s.BowlerId, sum(q.Games) as Games, sum(q.Score) as Pinfall
		from dbo.Stats s
		join dbo.Stats_QualifyingStats q on q.Id = s.Id
		group by s.TournamentId, s.BowlerId
		""")).AsEnumerable()
		.ToDictionary(
			r => (Tournament: r.Field<int>("TournamentId"), Bowler: r.Field<int>("BowlerId")),
			r => (Games: r.Field<int>("Games"), Pinfall: r.Field<int>("Pinfall")));

	var tournaments = (await QuerySoftwareDatabaseAsync(
		"select Id, [Start], [End], YearlyStatEligible from dbo.Tournaments")).AsEnumerable()
		.Select(r => new SoftwareTournament(r.Field<int>("Id"), r.Field<DateTime>("Start"), r.Field<DateTime>("End"),
			r.Field<bool>("YearlyStatEligible")))
		.ToList();

	await FixPastSeasonsAsync(matchRows, qualifying, tournaments);
	await RebuildCurrentSeasonAsync(matchRows, qualifying, tournaments);
	CheckHighAverageAwards();
}

async Task FixPastSeasonsAsync(
	List<MatchRow> matchRows,
	Dictionary<(int Tournament, int Bowler), (int Games, int Pinfall)> qualifying,
	List<SoftwareTournament> tournaments)
{
	var oldRows = matchRows.Select(r => Undo.TryGetValue(r.Id, out var undo) ? undo(r) : r).ToList();
	oldRows.AddRange(oldRows.Where(r => CountedTwice.Contains(r.Id)).ToList());

	// Each corrected row affects its bowler then and now.
	var touched = matchRows.Concat(oldRows)
		.Where(r => Undo.ContainsKey(r.Id))
		.Select(r => (r.TournamentId, r.BowlerId))
		.ToHashSet();

	// A reassigned row with no qualifying row also changes tournament counts and field average, not handled here.
	touched.Where(t => !qualifying.ContainsKey((t.TournamentId, t.BowlerId)))
		.Select(t => new { SoftwareTournamentId = t.TournamentId, SoftwareBowlerId = t.BowlerId })
		.Dump("Check by hand: no qualifying row (tournament counts and field average may be off)");

	var seasons = Seasons.Where(s => s.StartDate.Year >= 2019 && s.EndDate.Year <= 2025)
		.OrderBy(s => s.StartDate).ToList();

	var report = new List<object>();
	var mismatched = new List<object>();
	var noRow = new List<object>();

	foreach (var season in seasons)
	{
		var seasonStart = season.StartDate.ToDateTime(TimeOnly.MinValue);
		var seasonEnd = season.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
		var inSeason = tournaments.Where(t => t.Start >= seasonStart && t.End < seasonEnd).ToList();
		var seasonIds = inSeason.Select(t => t.Id).ToHashSet();
		var eligible = inSeason.Where(t => t.StatEligible).Select(t => t.Id).ToHashSet();

		var bowlerIds = touched.Where(t => seasonIds.Contains(t.TournamentId))
			.Select(t => t.BowlerId).Distinct().Order().ToList();

		if (bowlerIds.Count == 0)
		{
			continue;
		}

		var stored = BowlerSeasonStats
			.Where(s => s.SeasonId == season.DomainId && bowlerIds.Contains(s.Bowler.LegacyId.Value))
			.Select(s => new { s.Bowler.LegacyId, Stats = s })
			.ToList()
			.ToDictionary(x => x.LegacyId.Value, x => x.Stats);

		foreach (var bowlerId in bowlerIds)
		{
			var before = Compute(oldRows, qualifying, eligible, bowlerId);
			var after = Compute(matchRows, qualifying, eligible, bowlerId);

			if (before == after)
			{
				continue;   // e.g. only a tournament that is not stat-eligible changed
			}

			if (!stored.TryGetValue(bowlerId, out var row))
			{
				noRow.Add(new { season.Description, SoftwareBowlerId = bowlerId, Expected = after });
				continue;
			}

			var changes = new List<(string Column, int Stored, int Before, int After, Action Apply)>();
			void Add(string column, int current, int was, int now, Action apply)
			{
				if (was != now) changes.Add((column, current, was, now, apply));
			}

			Add("MatchPlayWins", row.MatchPlayWins, before.Wins, after.Wins, () => row.MatchPlayWins = after.Wins);
			Add("MatchPlayLosses", row.MatchPlayLosses, before.Losses, after.Losses, () => row.MatchPlayLosses = after.Losses);
			Add("MatchPlayGames", row.MatchPlayGames, before.Games, after.Games, () => row.MatchPlayGames = after.Games);
			Add("MatchPlayPinfall", row.MatchPlayPinfall, before.Pinfall, after.Pinfall, () => row.MatchPlayPinfall = after.Pinfall);
			Add("MatchPlayHighGame", row.MatchPlayHighGame, before.HighGame, after.HighGame, () => row.MatchPlayHighGame = after.HighGame);
			Add("TotalGames", row.TotalGames, before.TotalGames, after.TotalGames, () => row.TotalGames = after.TotalGames);
			Add("TotalPinfall", row.TotalPinfall, before.TotalPinfall, after.TotalPinfall, () => row.TotalPinfall = after.TotalPinfall);
			Add("Finals", row.Finals, before.Finals, after.Finals, () => row.Finals = after.Finals);

			var pending = changes.Where(c => c.Stored != c.After).ToList();
			if (pending.Count == 0)
			{
				continue;   // already fixed
			}

			// One unexpected column leaves the whole row alone.
			var unexpected = pending.Any(c => c.Stored != c.Before);
			if (!unexpected)
			{
				corrected[(season.DomainId, row.BowlerId)] = (after.TotalGames, after.TotalPinfall);
			}

			foreach (var c in pending)
			{
				(unexpected ? mismatched : report).Add(new
				{
					season.Description,
					SoftwareBowlerId = bowlerId,
					c.Column,
					c.Stored,
					c.Before,
					New = c.After
				});
			}

			if (!unexpected && Commit)
			{
				pending.ForEach(c => c.Apply());
				row.LastUpdatedUtc = DateTime.UtcNow;
			}
		}
	}

	report.Dump(Commit ? "Columns updated" : "Columns to update");
	mismatched.Dump("Not updated: stored value is neither the old nor the new figure (check by hand)");
	noRow.Dump("Not updated: no season stat row on the website");

	if (Commit)
	{
		await SaveChangesAsync();
		"Committed".Dump();
	}
}

// As LegacySeasonStatsCalculator: stat-eligible tournaments only.
static Totals Compute(
	List<MatchRow> matchRows,
	Dictionary<(int Tournament, int Bowler), (int Games, int Pinfall)> qualifying,
	HashSet<int> eligible,
	int bowlerId)
{
	var matches = matchRows.Where(r => r.BowlerId == bowlerId && eligible.Contains(r.TournamentId)).ToList();
	var bowled = qualifying.Where(q => q.Key.Bowler == bowlerId && eligible.Contains(q.Key.Tournament))
		.Select(q => q.Value).ToList();

	return new Totals(
		Wins: matches.Count(r => r.Winner),
		Losses: matches.Count(r => !r.Winner),
		Games: matches.Sum(r => r.Games),
		Pinfall: matches.Sum(r => r.Score),
		HighGame: matches.Select(r => r.HighGame).DefaultIfEmpty().Max(),
		TotalGames: bowled.Sum(q => q.Games) + matches.Sum(r => r.Games),
		TotalPinfall: bowled.Sum(q => q.Pinfall) + matches.Sum(r => r.Score),
		Finals: matches.Select(r => r.TournamentId).Distinct().Count());
}

async Task RebuildCurrentSeasonAsync(
	List<MatchRow> matchRows,
	Dictionary<(int Tournament, int Bowler), (int Games, int Pinfall)> qualifying,
	List<SoftwareTournament> tournaments)
{
	var season = Seasons.Single(s => s.EndDate.Year == 2026);
	var seasonStart = season.StartDate.ToDateTime(TimeOnly.MinValue);
	var seasonEnd = season.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
	var eligible = tournaments.Where(t => t.Start >= seasonStart && t.End < seasonEnd && t.StatEligible)
		.Select(t => t.Id).ToHashSet();

	var bowlerIds = matchRows.Where(r => RebuildTournaments.Contains(r.TournamentId))
		.Select(r => r.BowlerId).Distinct().ToList();

	// Preview: every bowler in the rebuilt tournaments whose stored figures differ from the Software.
	var stored = BowlerSeasonStats.AsNoTracking()
		.Where(s => s.SeasonId == season.DomainId && bowlerIds.Contains(s.Bowler.LegacyId.Value))
		.Select(s => new { s.Bowler.LegacyId, Stats = s })
		.ToList();

	var preview = new List<object>();
	foreach (var x in stored)
	{
		var now = Compute(matchRows, qualifying, eligible, x.LegacyId.Value);
		var s = x.Stats;
		var was = new Totals(s.MatchPlayWins, s.MatchPlayLosses, s.MatchPlayGames, s.MatchPlayPinfall,
			s.MatchPlayHighGame, s.TotalGames, s.TotalPinfall, s.Finals);

		if (was != now)
		{
			corrected[(season.DomainId, s.BowlerId)] = (now.TotalGames, now.TotalPinfall);
			preview.Add(new { SoftwareBowlerId = x.LegacyId, Stored = was, Expected = now });
		}
	}

	preview.Dump("2026: expected changes", 2);

	if (!Commit)
	{
		return;
	}

	var before = Snapshot(season.DomainId);
	var started = DateTime.UtcNow;

	using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
	http.DefaultRequestHeaders.Add("X-Api-Key", Util.GetPassword("neba.legacy.apikey"));

	foreach (var id in RebuildTournaments)
	{
		using var response = await http.PostAsJsonAsync("legacy/tournaments/stats/update", new { tournamentId = id });
		response.EnsureSuccessStatusCode();
	}

	// The route only queues. The rebuild replaces every row, so a new timestamp shows it has finished.
	bool Rebuilt() => BowlerSeasonStats.Any(s => s.SeasonId == season.DomainId && s.LastUpdatedUtc > started);

	for (var attempt = 0; attempt < 24 && !Rebuilt(); attempt++)
	{
		await Task.Delay(TimeSpan.FromSeconds(5));
	}

	if (!Rebuilt())
	{
		"Not finished: check alerts, then run again".Dump("2026 rebuild");
		return;
	}

	var after = Snapshot(season.DomainId);
	before.Keys.Union(after.Keys)
		.Where(id => !Equals(before.GetValueOrDefault(id), after.GetValueOrDefault(id)))
		.Select(id => new { BowlerId = id, Before = before.GetValueOrDefault(id), After = after.GetValueOrDefault(id) })
		.Dump("2026: rows changed by the rebuild", 2);

	foreach (var key in corrected.Keys.Where(k => k.Season == season.DomainId).ToList())
	{
		corrected.Remove(key);   // the stored rows are now current
	}
}

Dictionary<string, object> Snapshot(string seasonId) => BowlerSeasonStats.AsNoTracking()
	.Where(s => s.SeasonId == seasonId)
	.Select(s => new
	{
		s.BowlerId, s.Tournaments, s.Entries, s.Cashes, s.Finals, s.TotalGames, s.TotalPinfall, s.FieldAverage,
		s.MatchPlayWins, s.MatchPlayLosses, s.MatchPlayGames, s.MatchPlayPinfall, s.MatchPlayHighGame,
		s.BowlerOfTheYearPoints, s.TournamentWinnings
	})
	.ToList()
	.ToDictionary(s => s.BowlerId, s => (object)s);

// As AssignHighAverageAwardJob.
void CheckHighAverageAwards()
{
	var problems = new List<object>();

	foreach (var season in Seasons.Where(s => s.StartDate.Year >= 2019 && s.EndDate.Year <= 2026).ToList())
	{
		var winners = HighAverageAwards.Where(a => a.Season.DomainId == season.DomainId)
			.Select(a => new { a.Bowler.DomainId, a.Bowler.LegacyId }).ToList();
		if (winners.Count == 0)
		{
			continue;
		}

		var minimumGames = (int)Math.Floor(4.5m * Tournaments.Count(t => t.SeasonId == season.DomainId && t.StatsEligible));

		var averages = BowlerSeasonStats.AsNoTracking().Where(s => s.SeasonId == season.DomainId)
			.Select(s => new { s.BowlerId, s.Bowler.LegacyId, s.TotalGames, s.TotalPinfall })
			.ToList()
			.Select(s =>
			{
				var (games, pinfall) = corrected.TryGetValue((season.DomainId, s.BowlerId), out var fix)
					? fix : (s.TotalGames, s.TotalPinfall);
				return (s.BowlerId, s.LegacyId, Games: games, Average: games == 0 ? 0m : (decimal)pinfall / games);
			})
			.Where(s => s.Games > 0 && s.Games >= minimumGames)
			.ToList();

		var top = averages.Max(s => s.Average);
		var leaders = averages.Where(s => s.Average == top).ToList();

		if (!leaders.Select(l => l.BowlerId).ToHashSet().SetEquals(winners.Select(w => w.DomainId)))
		{
			problems.Add(new
			{
				season.Description,
				Awarded = winners.Select(w => w.LegacyId).ToList(),
				Leader = leaders.Select(l => new { SoftwareBowlerId = l.LegacyId, l.Average, l.Games }).ToList()
			});
		}
	}

	problems.Dump("High average award differs from the leader (empty is good)", 2);
}

async Task<DataTable> QuerySoftwareDatabaseAsync(string query)
{
	using SqlConnection connection = new(Util.GetPassword("nebamgmtv3.connectionstring"));
	await connection.OpenAsync();

	using SqlCommand command = new(query, connection);
	DataTable table = new();
	await Task.Run(() => new SqlDataAdapter(command).Fill(table));
	return table;
}

record MatchRow(int Id, int TournamentId, int BowlerId, int Score, int Games, int HighGame, bool Winner)
{
	// Every corrected score is a single game.
	public MatchRow WithScore(int score) => this with { Score = score, HighGame = score };
}

record SoftwareTournament(int Id, DateTime Start, DateTime End, bool StatEligible);

record Totals(int Wins, int Losses, int Games, int Pinfall, int HighGame, int TotalGames, int TotalPinfall, int Finals);
