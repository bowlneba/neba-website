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
  <Namespace>Microsoft.EntityFrameworkCore</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
  <RuntimeVersion>10.0</RuntimeVersion>
</Query>

// Loads every Survivor Round AND the Placement Round of ONE pre-2026 Series into the website database.
// Scores come from the legacy Software database. Squads, tournaments and bowlers match on legacy ids only, never on names.
// Placement tournament places: legacy places are real. Every other bowler in that tournament (field or not) gets a
// simulated place after the last real one, by highest qualifying block (then high game). These are SAVED to
// historical.tournament_results.place, as if full results had been entered. A match play bowler with no legacy place
// takes a missing number among the real places instead.
// Placement Round order: match play bowlers first, by the round they lost in (champion first, then the later the round
// the better) and, within a round, by the score of that losing match; then everyone else by place; then those with no
// result row, by name. Ties are left in place order, to be settled with the prize money.
// Idempotent, following the website's Recompute: a Computed stage with the same output is not written; a changed one is
// replaced; an Official one is reset to Computed (needs _resetOfficial), and an Official Placement also loses its
// payouts, Finale order and finalist replacements.
// Qualifying entries, the point list, prizes, points, prize money and squad scores are not touched.
// The last outputs list the bowlers advancing to the Placement Round (by name), then the Placement standings.
//
// Run only after steps 1 to 4 of docs/plans/series-points-list.md#the-pre-2026-load.
// The calculations are copies of SurvivorComputation.cs and PlacementComputation.cs in src/Neba.Api/Features/Series/Domain.

string _seriesId = "01M938W77YHZFC7D7D3F4ZJ675";     // series.domain_id, the id in the website URL. Blank prompts for it.
bool _commit = false;      // false: check and dump only
bool _resetOfficial = false;     // true: allow Official stages to go back to Computed

// Stored values of StageKind and StageStatus.
const int Qualifying = 1, Survivor = 2, Placement = 3;
const int Pending = 0, Computed = 1, Official = 2;

async Task Main()
{
	var seriesId = (string.IsNullOrWhiteSpace(_seriesId) ? Util.ReadLine("Series id") : _seriesId).Trim().ToUpperInvariant();

	// One transaction for the reads and the writes. RepeatableRead makes the commit fail, instead of overwriting,
	// if someone changes the Series on the website while this runs. Disposing without a commit rolls back.
	await using var transaction = await Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);

	var failures = new List<string>();
	var plan = await ReadAndCheckAsync(seriesId, failures);

	if (failures.Count > 0)
	{
		failures.Dump($"REFUSED: {failures.Count} failure(s). Nothing was written.");
		return;
	}

	var rounds = Calculate(plan);
	var placement = CalculatePlacement(plan, rounds);
	var changes = DecideChanges(plan, rounds, placement);
	Report(plan, rounds);
	ReportChanges(plan, changes);

	if (!_commit)
	{
		"Check only: nothing was written. Set _commit = true to write.".Dump();
	}
	else if (changes.Any(c => c.ResetsOfficial) && !_resetOfficial)
	{
		"REFUSED: this would reset Official stages. Set _resetOfficial = true to allow it. Nothing was written.".Dump();
	}
	else if (!changes.Any(c => c.Writes) && plan.Placement?.Fills.Count is null or 0)
	{
		"Everything is already up to date. Nothing was written.".Dump();
	}
	else
	{
		await WriteAsync(plan, changes);
		await transaction.CommitAsync();

		$"Committed {changes.Count(c => c.Writes)} stage(s) and {plan.Placement?.Fills.Count ?? 0} tournament place(s) of {plan.Series.Name}.".Dump();
		new[]
		{
			"1. Restart the API (it caches these reads).",
			"2. Mark each Computed round official on the website, in order. Enter the prize fund before the Placement Round.",
			"3. NEVER use Recompute on a Survivor Round, a Qualifying tournament or the point list of this Series. " +
				"The website has no game scores for these squads, so a round cannot be calculated again and turns Stale.",
			"A change to a Survivor Round's tournament, squads or results can also turn these rounds Stale. " +
				"Running this query again clears that."
		}.Dump("Next steps");
	}

	DumpPlacementBowlers(rounds);
	DumpStandings(placement);
}

#region Read and check

async Task<LoadPlan> ReadAndCheckAsync(string seriesId, List<string> failures)
{
	var series = (await Database.SqlQuery<SeriesRow>($"""
		SELECT id AS "DbId", name AS "Name", points_list_status AS "PointsListStatus",
		       points_list_is_stale AS "PointsListIsStale", version AS "Version",
		       finale_finalist_count AS "FinalistCount",
		       (SELECT count(*)::int FROM app.series_payouts p WHERE p.series_id = app.series.id) AS "PayoutCount"
		FROM app.series
		WHERE domain_id = {seriesId}
		""").ToListAsync()).SingleOrDefault();

	if (series is null)
	{
		failures.Add($"Series '{seriesId}' was not found.");
		return null;
	}

	var stages = (await Database.SqlQuery<StageRow>($"""
		SELECT st.id AS "DbId", st.stage_order AS "Order", st.kind AS "Kind", st.status AS "Status",
		       st.advancing_count AS "AdvancingCount", st.tournament_id AS "TournamentId", t.name AS "TournamentName",
		       st.squad_date AS "SquadDate", st.squad_start_time AS "SquadStartTime", st.squad_id AS "SquadId",
		       st.is_stale AS "IsStale", t.legacy_id AS "TournamentLegacyId"
		FROM app.series_stages st
		INNER JOIN app.tournaments t ON t.domain_id = st.tournament_id
		WHERE st.series_id = {series.DbId}
		""").ToListAsync()).OrderBy(s => s.Order).ToList();

	var survivorStages = stages.Where(s => s.Kind == Survivor).ToList();

	if (survivorStages.Count == 0)
		failures.Add($"{series.Name} has no Survivor stage.");

	if (series.PointsListStatus != Official)
		failures.Add($"The point list is not Official (points_list_status = {series.PointsListStatus}).");

	foreach (var stage in stages.Where(s => s.Kind == Qualifying && s.Status != Official))
		failures.Add($"{stage.Label}: the Qualifying stage is not Official (status = {stage.Status}).");

	var field = await Database.SqlQuery<BowlerRow>($"""
		SELECT b.domain_id AS "Id", b.legacy_id AS "LegacyId",
		       concat_ws(' ', b.first_name, b.last_name, b.suffix) AS "Name",
		       b.first_name AS "FirstName", b.last_name AS "LastName", b.suffix AS "Suffix"
		FROM app.series_field_entries e
		INNER JOIN app.bowlers b ON b.domain_id = e.bowler_id
		WHERE e.series_id = {series.DbId}
		""").ToListAsync();

	foreach (var bowler in field.Where(b => b.LegacyId is null))
		failures.Add($"Field bowler {bowler.Name} ({bowler.Id}) has no legacy_id.");

	var websiteBowlers = (await Database.SqlQuery<BowlerRow>($"""
		SELECT domain_id AS "Id", legacy_id AS "LegacyId",
		       concat_ws(' ', first_name, last_name, suffix) AS "Name",
		       first_name AS "FirstName", last_name AS "LastName", suffix AS "Suffix"
		FROM app.bowlers
		WHERE legacy_id IS NOT NULL
		""").ToListAsync()).GroupBy(b => b.LegacyId.Value).ToDictionary(g => g.Key, g => g.First());

	var sources = new List<RoundSource>();

	foreach (var stage in survivorStages)
	{
		var squad = await FindSquadAsync(stage, failures);
		if (squad is null)
			continue;

		if (squad.LegacyId is not int squadLegacyId)
		{
			failures.Add($"{stage.Label}: squad {squad.Id} has no legacy_id.");
			continue;
		}

		var records = await ReadLegacyRecordsAsync(squadLegacyId);

		if (records.Count == 0)
			failures.Add($"{stage.Label}: the legacy database has no records for squad {squadLegacyId}.");

		foreach (var duplicate in records.GroupBy(r => r.BowlerId).Where(g => g.Count() > 1))
			failures.Add($"{stage.Label}: legacy bowler {duplicate.Key} has {duplicate.Count()} records on squad {squadLegacyId}.");

		var stored = await Database.SqlQuery<OutcomeRow>($"""
			SELECT bowler_id AS "BowlerId", block_total AS "BlockTotal", advanced AS "Advanced"
			FROM app.series_survivor_outcomes
			WHERE series_stage_id = {stage.DbId}
			""").ToListAsync();

		sources.Add(new RoundSource(stage, squad, records, stored));
	}

	var placementSource = await ReadPlacementAsync(series, stages.SingleOrDefault(s => s.Kind == Placement), websiteBowlers, failures);

	return new LoadPlan(series, field, websiteBowlers, sources, placementSource);
}

// Null when the Series has no Placement stage.
async Task<PlacementSource> ReadPlacementAsync(
	SeriesRow series, StageRow stage, Dictionary<int, BowlerRow> websiteBowlers, List<string> failures)
{
	if (stage is null)
		return null;

	// As the website reads them: its own results, and the historical ones only when it has none.
	var results = await Database.SqlQuery<ResultRow>($"""
		SELECT r.bowler_id AS "BowlerId", r.place AS "Place"
		FROM app.tournament_results r
		INNER JOIN app.tournaments t ON t.id = r.tournament_id
		WHERE t.domain_id = {stage.TournamentId}
		""").ToListAsync();

	var historical = results.Count == 0;     // only historical places can be blank, so only they are simulated

	if (historical)
	{
		results = await Database.SqlQuery<ResultRow>($"""
			SELECT b.domain_id AS "BowlerId", r.place AS "Place"
			FROM historical.tournament_results r
			INNER JOIN app.tournaments t ON t.id = r.tournament_id
			INNER JOIN app.bowlers b ON b.id = r.bowler_id
			WHERE t.domain_id = {stage.TournamentId}
			""").ToListAsync();
	}

	if (results.Count == 0)
		failures.Add($"{stage.Label}: the tournament has no results.");

	IReadOnlyList<LegacyRecord> records = [];
	var legacyPlaces = new Dictionary<int, int>();
	var matchPlay = new Dictionary<int, Elimination>();
	if (stage.TournamentLegacyId is int tournamentLegacyId)
	{
		records = await ReadLegacyTournamentRecordsAsync(tournamentLegacyId);
		if (records.Count == 0)
			failures.Add($"{stage.Label}: the legacy database has no qualifying records for tournament {tournamentLegacyId}.");

		legacyPlaces = await ReadLegacyPlacesAsync(tournamentLegacyId);
		matchPlay = await ReadEliminationsAsync(tournamentLegacyId);
		if (historical && legacyPlaces.Count == 0)
			failures.Add($"{stage.Label}: the legacy database has no finishing places for tournament {tournamentLegacyId}.");
	}
	else
		failures.Add($"{stage.Label}: the tournament has no legacy_id.");

	var stored = await Database.SqlQuery<PositionRow>($"""
		SELECT bowler_id AS "BowlerId", computed_position AS "ComputedPosition", bowled AS "Bowled"
		FROM app.series_positions
		WHERE series_id = {series.DbId}
		""").ToListAsync();

	var places = results
		.GroupBy(r => r.BowlerId)
		.ToDictionary(g => g.Key, g => g.Where(r => r.Place > 0).Min(r => r.Place));

	var simulated = historical && legacyPlaces.Count > 0
		? SimulatePlaces(records, legacyPlaces, matchPlay, places, websiteBowlers)
		: [];

	foreach (var s in simulated.Where(s => s.HasResultRow))
		places[s.BowlerId] = s.Place;

	return new PlacementSource(stage, places, simulated, records, matchPlay, stored);
}

// By legacy bowler id: the match each match play bowler lost. The champion lost none: round 0, with the final's score.
// Round is the number of bowlers left (32, 16, 8, 4, 2), so a smaller one went further.
async Task<Dictionary<int, Elimination>> ReadEliminationsAsync(int tournamentLegacyId)
{
	using SqlConnection connection = new(Util.GetPassword("nebamgmtv3.connectionstring"));
	await connection.OpenAsync();

	using SqlCommand command = new("""
		SELECT s.BowlerId, m.Round, m.Score, m.Winner
		FROM Stats s
		INNER JOIN Stats_MatchPlayStats m ON s.Id = m.Id
		WHERE s.TournamentId = @id
		""", connection);
	command.Parameters.Add("@id", SqlDbType.Int).Value = tournamentLegacyId;

	var matches = new List<(int BowlerId, int Round, int Score, bool Winner)>();
	using var reader = await command.ExecuteReaderAsync();
	while (await reader.ReadAsync())
	{
		matches.Add((
			Convert.ToInt32(reader["BowlerId"]),
			Convert.ToInt32(reader["Round"]),
			Convert.ToInt32(reader["Score"]),
			Convert.ToBoolean(reader["Winner"])));
	}

	return matches.GroupBy(m => m.BowlerId).ToDictionary(g => g.Key, g =>
	{
		var lost = g.Where(m => !m.Winner).OrderBy(m => m.Round).ToList();
		return lost.Count > 0
			? new Elimination(lost[0].Round, lost[0].Score)
			: new Elimination(0, g.OrderBy(m => m.Round).First().Score);
	});
}

// placesNow: the website's places by bowler id, one entry per result row.
List<SimulatedPlace> SimulatePlaces(
	IReadOnlyList<LegacyRecord> records, Dictionary<int, int> legacyPlaces,
	Dictionary<int, Elimination> matchPlay, Dictionary<string, int?> placesNow, Dictionary<int, BowlerRow> websiteBowlers)
{
	var lastReal = legacyPlaces.Values.Max();

	int? PlaceNow(int legacyId)
		=> websiteBowlers.TryGetValue(legacyId, out var b) ? placesNow.GetValueOrDefault(b.Id) : null;

	// Real: a legacy place, or a website place at or before the last real one (entered by hand). A website place after it
	// is one this query simulated earlier, so it is calculated again.
	bool IsReal(int legacyId) => legacyPlaces.ContainsKey(legacyId) || PlaceNow(legacyId) <= lastReal;

	var bestBlocks = records
		.Where(r => r.Games > 0 && !IsReal(r.BowlerId))
		.GroupBy(r => r.BowlerId)
		.ToDictionary(g => g.Key, g => g.OrderByDescending(r => r.Score).ThenByDescending(r => r.HighGame).First());

	SimulatedPlace Make(int legacyId, int place, bool fromGap)
	{
		var bowler = websiteBowlers.GetValueOrDefault(legacyId);
		var block = bestBlocks.GetValueOrDefault(legacyId);

		return new SimulatedPlace(
			place, legacyId, bowler?.Id, bowler?.Name, block?.Score, block?.HighGame,
			PlaceNow(legacyId), bowler is not null && placesNow.ContainsKey(bowler.Id), fromGap);
	}

	// Match play bowlers with no place take the numbers missing among the real ones.
	var taken = legacyPlaces.Values
		.Concat(websiteBowlers.Keys.Where(id => !legacyPlaces.ContainsKey(id) && PlaceNow(id) <= lastReal).Select(id => PlaceNow(id).Value))
		.ToHashSet();

	var gapFills = matchPlay
		.Where(m => !IsReal(m.Key))
		.OrderBy(m => m.Value.Round)
		.ThenByDescending(m => m.Value.Score)
		.ThenBy(m => m.Key)
		.Zip(Enumerable.Range(1, lastReal).Where(p => !taken.Contains(p)))
		.Select(x => Make(x.First.Key, x.Second, true));

	var byBlock = bestBlocks.Values
		.Where(r => !matchPlay.ContainsKey(r.BowlerId))
		.OrderByDescending(r => r.Score)
		.ThenByDescending(r => r.HighGame)
		.ThenBy(r => r.BowlerId)
		.Select((r, i) => Make(r.BowlerId, lastReal + 1 + i, false));

	return gapFills.Concat(byBlock).ToList();
}

async Task<Dictionary<int, int>> ReadLegacyPlacesAsync(int tournamentLegacyId)
{
	using SqlConnection connection = new(Util.GetPassword("nebamgmtv3.connectionstring"));
	await connection.OpenAsync();

	using SqlCommand command = new("""
		SELECT s.BowlerId, MIN(r.Place) AS Place
		FROM Stats s
		INNER JOIN Stats_ResultsStats r ON s.Id = r.Id
		WHERE s.TournamentId = @id AND r.Place > 0
		GROUP BY s.BowlerId
		""", connection);
	command.Parameters.Add("@id", SqlDbType.Int).Value = tournamentLegacyId;

	var places = new Dictionary<int, int>();
	using var reader = await command.ExecuteReaderAsync();
	while (await reader.ReadAsync())
		places.Add(Convert.ToInt32(reader["BowlerId"]), Convert.ToInt32(reader["Place"]));

	return places;
}

// squads.tournament_id is the integer key; series_stages.tournament_id is the tournament's domain id.
async Task<SquadRow> FindSquadAsync(StageRow stage, List<string> failures)
{
	if (stage.SquadDate is not DateOnly date || stage.SquadStartTime is not TimeOnly time)
	{
		failures.Add($"{stage.Label}: has no squad date and time.");
		return null;
	}

	var squads = await Database.SqlQuery<SquadRow>($"""
		SELECT sq.domain_id AS "Id", sq.legacy_id AS "LegacyId",
		       sq.bowling_date_time_utc AT TIME ZONE 'America/New_York' AS "EasternStart"
		FROM app.squads sq
		INNER JOIN app.tournaments t ON t.id = sq.tournament_id
		WHERE t.domain_id = {stage.TournamentId}
		""").ToListAsync();

	var matches = squads
		.Where(s => stage.SquadId is not null
			? s.Id == stage.SquadId
			: DateOnly.FromDateTime(s.EasternStart) == date
				&& s.EasternStart.Hour == time.Hour
				&& s.EasternStart.Minute == time.Minute)
		.ToList();

	if (matches.Count == 1)
		return matches[0];

	var wanted = stage.SquadId is not null ? $"squad_id {stage.SquadId}" : $"{date:yyyy-MM-dd} {time:HH:mm} Eastern";
	var available = string.Join(", ", squads.OrderBy(s => s.EasternStart).Select(s => $"{s.EasternStart:yyyy-MM-dd HH:mm}"));
	failures.Add($"{stage.Label}: {matches.Count} squads match {wanted}. Tournament squads: {(available == "" ? "none" : available)}.");
	return null;
}

Task<IReadOnlyList<LegacyRecord>> ReadLegacyRecordsAsync(int squadLegacyId)
	=> QueryLegacyAsync("q.SquadId = @id", squadLegacyId);

// Every qualifying block of every squad in the tournament.
Task<IReadOnlyList<LegacyRecord>> ReadLegacyTournamentRecordsAsync(int tournamentLegacyId)
	=> QueryLegacyAsync("s.TournamentId = @id", tournamentLegacyId);

async Task<IReadOnlyList<LegacyRecord>> QueryLegacyAsync(string filter, int id)
{
	using SqlConnection connection = new(Util.GetPassword("nebamgmtv3.connectionstring"));
	await connection.OpenAsync();

	using SqlCommand command = new($"""
		SELECT s.BowlerId, q.Score, q.Games, q.HighGame
		FROM Stats s
		INNER JOIN Stats_QualifyingStats q ON s.Id = q.Id
		WHERE {filter}
		""", connection);
	command.Parameters.Add("@id", SqlDbType.Int).Value = id;

	var records = new List<LegacyRecord>();
	using var reader = await command.ExecuteReaderAsync();
	while (await reader.ReadAsync())
	{
		records.Add(new LegacyRecord(
			Convert.ToInt32(reader["BowlerId"]),
			Convert.ToInt32(reader["Score"]),
			Convert.ToInt32(reader["Games"]),
			Convert.ToInt32(reader["HighGame"])));
	}

	return records;
}

#endregion

#region Calculate

// Mirrors SurvivorComputation.Compute. Score is the block total; no handicap or bonus pins.
List<Round> Calculate(LoadPlan plan)
{
	var rounds = new List<Round>();
	var field = plan.Field;

	foreach (var source in plan.Sources)   // already in stage_order
	{
		var totals = source.Records.Where(r => r.Games > 0).ToDictionary(r => r.BowlerId, r => r.Score);
		var count = source.Stage.AdvancingCount ?? 0;

		var bowled = field
			.Where(b => totals.ContainsKey(b.LegacyId.Value))
			.Select(b => (Bowler: b, Total: totals[b.LegacyId.Value]))
			.OrderByDescending(x => x.Total)
			.ToList();

		var cutoff = count switch
		{
			<= 0 => int.MaxValue,
			_ when bowled.Count <= count => int.MinValue,
			_ => bowled[count - 1].Total,
		};

		var advanced = bowled.Where(x => x.Total >= cutoff).Select(x => x.Bowler.Id).ToHashSet();

		var outcomes = field
			.Select(b => new Outcome(
				b,
				totals.TryGetValue(b.LegacyId.Value, out var total) ? total : null,
				advanced.Contains(b.Id)))
			.OrderByDescending(o => o.BlockTotal)   // nulls (did not bowl) sort last
			.ThenBy(o => o.Bowler.Name)
			.ToList();

		var inField = field.Select(b => b.LegacyId.Value).ToHashSet();
		var ignored = source.Records
			.Where(r => !inField.Contains(r.BowlerId))
			.OrderByDescending(r => r.Score)
			.Select(r => new IgnoredRecord(
				r.BowlerId,
				r.Score,
				r.Games,
				plan.WebsiteBowlers.ContainsKey(r.BowlerId) ? "Not in the field for this round" : "Matches no website bowler"))
			.ToList();

		rounds.Add(new Round(source, outcomes, ignored, bowled.Count, advanced.Count));

		field = field.Where(b => advanced.Contains(b.Id)).ToList();
	}

	return rounds;
}

#endregion

#region Report

void Report(LoadPlan plan, List<Round> rounds)
{
	new { plan.Series.Name, plan.Series.Version, FieldSize = plan.Field.Count, SurvivorRounds = rounds.Count, Commit = _commit, ResetOfficial = _resetOfficial }
		.Dump("Series");

	if (plan.Series.PointsListIsStale)
		"WARNING: the point list is marked Stale. Check it before committing.".Dump();

	if (plan.Field.Count == 0)
		"WARNING: the Series Field is empty, so no outcome rows would be written.".Dump();

	foreach (var round in rounds)
	{
		var (stage, squad, _, _) = round.Source;
		var advancers = round.Outcomes.Where(o => o.Advanced).ToList();

		new
		{
			Stage = stage.Label,
			SquadId = squad.Id,
			SquadStartEastern = squad.EasternStart,
			SquadLegacyId = squad.LegacyId,
			FieldSize = round.Outcomes.Count,
			Bowled = round.BowledCount,
			CutScore = advancers.Min(o => o.BlockTotal),
			stage.AdvancingCount,
			Advancing = round.AdvancingCount
		}.Dump($"Round: {stage.Label}");

		if (round.AdvancingCount != stage.AdvancingCount)
			$"NOTE: {stage.Label} advances {round.AdvancingCount}, but advancing_count is {stage.AdvancingCount}.".Dump();

		round.Outcomes
			.Select(o => new { Bowler = o.Bowler.Name, BowlerId = o.Bowler.Id, LegacyId = o.Bowler.LegacyId, o.BlockTotal, o.Advanced })
			.Dump($"Calculated rows: {stage.Label}", noTotals: true);

		if (round.Ignored.Count > 0)
			round.Ignored.Dump($"Ignored legacy records: {stage.Label}", noTotals: true);
	}
}

// Those who advance from the last Survivor Round make up the Placement Round.
void DumpPlacementBowlers(List<Round> rounds)
{
	var advancing = rounds[^1].Outcomes
		.Where(o => o.Advanced)
		.Select(o => o.Bowler)
		.OrderBy(b => b.LastName, StringComparer.CurrentCultureIgnoreCase)
		.ThenBy(b => b.FirstName, StringComparer.CurrentCultureIgnoreCase)
		.Select(b => new { b.LastName, b.FirstName, b.Suffix })
		.ToList();

	advancing.Dump($"Advancing to the Placement Round ({advancing.Count})", noTotals: true);
}

#endregion

#region Placement

// The field is those who advanced from the last Survivor Round.
List<Standing> CalculatePlacement(LoadPlan plan, List<Round> rounds)
{
	if (plan.Placement is null)
		return [];

	var field = rounds[^1].Outcomes.Where(o => o.Advanced).Select(o => o.Bowler).ToList();

	var places = plan.Placement.Places;

	// Highest block, for the report only.
	var blocks = plan.Placement.Records
		.Where(r => r.Games > 0)
		.GroupBy(r => r.BowlerId)
		.ToDictionary(g => g.Key, g => g.Max(r => r.Score));

	var entries = field.Select(b =>
	{
		var bowled = places.TryGetValue(b.Id, out var place);
		int? block = blocks.TryGetValue(b.LegacyId.Value, out var score) ? score : null;
		var lost = bowled ? plan.Placement.MatchPlay.GetValueOrDefault(b.LegacyId.Value) : null;
		return (Bowler: b, Place: place, Block: block, Bowled: bowled, Lost: lost);
	});

	return entries
		.OrderByDescending(e => e.Bowled)
		.ThenBy(e => e.Lost?.Round ?? int.MaxValue)
		.ThenByDescending(e => e.Lost?.Score)
		.ThenBy(e => e.Place is null)
		.ThenBy(e => e.Place)
		.ThenBy(e => e.Bowled ? "" : e.Bowler.LastName, StringComparer.InvariantCultureIgnoreCase)
		.ThenBy(e => e.Bowled ? "" : e.Bowler.FirstName, StringComparer.InvariantCultureIgnoreCase)
		.ThenBy(e => e.Bowler.Id, StringComparer.Ordinal)
		.Select((e, i) => new Standing(
			i + 1, e.Bowler, e.Place, e.Lost, e.Block, e.Bowled,
			plan.Series.FinalistCount is int n ? i + 1 <= n : null))
		.ToList();
}

void DumpStandings(List<Standing> standings)
{
	if (standings.Count == 0)
		return;

	standings
		.Select(s => new
		{
			s.Position,
			Bowler = s.Bowler.Name,
			Finish = s.Place,
			MatchPlay = s.Lost switch
			{
				null => "",
				{ Round: 0 } => $"Champion - {s.Lost.Score}",
				_ => $"Lost round of {s.Lost.Round} - {s.Lost.Score}"
			},
			s.QualifyingBlock,
			s.Bowled,
			s.IsFinalist
		})
		.Dump($"Placement Round standings ({standings.Count})", noTotals: true);

	// The website orders those who bowled by place alone, with no place last.
	var bowled = standings.Where(s => s.Bowled).ToList();
	var byPlace = bowled.OrderBy(s => s.Place is null).ThenBy(s => s.Place).ThenBy(s => s.Bowler.Id, StringComparer.Ordinal);
	if (!byPlace.SequenceEqual(bowled))
		"WARNING: this order differs from the website's (place only). Do NOT Recompute the Placement Round on the website.".Dump();
}

#endregion

#region Write

// The website's Recompute rules, stage by stage.
List<StageChange> DecideChanges(LoadPlan plan, List<Round> rounds, List<Standing> placement)
{
	var changes = rounds.Select(round =>
	{
		var source = round.Source;
		var same = source.Stored.Select(o => (o.BowlerId, o.BlockTotal, o.Advanced)).ToHashSet()
			.SetEquals(round.Outcomes.Select(o => (o.Bowler.Id, o.BlockTotal, o.Advanced)));

		return new StageChange(source.Stage, same, source.Stage.SquadId != source.Squad.Id, source.Squad.Id, round, null);
	}).ToList();

	if (plan.Placement is not null)
	{
		var same = plan.Placement.Stored.Select(p => (p.BowlerId, p.ComputedPosition, p.Bowled)).ToHashSet()
			.SetEquals(placement.Select(s => (s.Bowler.Id, s.Position, s.Bowled)));

		changes.Add(new StageChange(plan.Placement.Stage, same, false, plan.Placement.Stage.SquadId, null, placement));
	}

	return changes;
}

void ReportChanges(LoadPlan plan, List<StageChange> changes)
{
	if (plan.Placement is { Simulated.Count: > 0 } placement)
	{
		placement.Simulated
			.Select(s => new { s.Place, Bowler = s.Name, s.LegacyBowlerId, s.Block, s.HighGame, s.PlaceNow, s.HasResultRow, s.MissingMatchPlayPlace })
			.Dump($"Filled places ({placement.Simulated.Count}), {placement.Fills.Count} to save", noTotals: true);

		if (placement.Simulated.Any(s => !s.HasResultRow))
			"NOTE: bowlers with HasResultRow = false keep their place number, but there is no row to save it to.".Dump();
	}

	changes.Select(c => new { Stage = c.Stage.Label, StatusNow = c.Stage.Status switch { Pending => "Pending", Computed => "Computed", _ => "Official" }, c.Action })
		.Dump("What a commit does", noTotals: true);

	if (plan.Series.PayoutCount > 0 && changes.Any(c => c.ResetsOfficial && c.Standings is not null))
		$"WARNING: resetting the Official Placement Round DELETES {plan.Series.PayoutCount} saved payout(s).".Dump();
}

async Task WriteAsync(LoadPlan plan, List<StageChange> changes)
{
	foreach (var fill in plan.Placement?.Fills ?? [])
	{
		var filled = await Database.ExecuteSqlAsync($"""
			UPDATE historical.tournament_results SET place = {fill.Place}
			WHERE tournament_id = (SELECT id FROM app.tournaments WHERE domain_id = {plan.Placement.Stage.TournamentId})
			  AND bowler_id = (SELECT id FROM app.bowlers WHERE domain_id = {fill.BowlerId})
			""");

		if (filled != 1)
			throw new InvalidOperationException($"{fill.Name}: expected to update 1 result row, updated {filled}. Nothing was committed.");
	}

	foreach (var change in changes.Where(c => c.Writes))
	{
		var stage = change.Stage;

		if (change.Round is { } round && !change.SameRows)
		{
			await Database.ExecuteSqlAsync($"DELETE FROM app.series_survivor_outcomes WHERE series_stage_id = {stage.DbId}");

			foreach (var outcome in round.Outcomes)
			{
				await Database.ExecuteSqlAsync($"""
					INSERT INTO app.series_survivor_outcomes (series_stage_id, bowler_id, block_total, advanced)
					VALUES ({stage.DbId}, {outcome.Bowler.Id}, {outcome.BlockTotal}, {outcome.Advanced})
					""");
			}
		}

		if (change.Standings is { } standings)
		{
			if (change.ResetsOfficial)
			{
				await Database.ExecuteSqlAsync($"DELETE FROM app.series_payouts WHERE series_id = {plan.Series.DbId}");
				await Database.ExecuteSqlAsync($"UPDATE app.series SET finale_official_at_utc = NULL WHERE id = {plan.Series.DbId}");
			}

			// An Official stage also drops its Finale order and finalist replacements, so its rows are rewritten.
			if (!change.SameRows || change.ResetsOfficial)
			{
				await Database.ExecuteSqlAsync($"DELETE FROM app.series_positions WHERE series_id = {plan.Series.DbId}");

				foreach (var s in standings)
				{
					await Database.ExecuteSqlAsync($"""
						INSERT INTO app.series_positions (series_id, bowler_id, position, bowled, is_finalist, computed_position, finale_position)
						VALUES ({plan.Series.DbId}, {s.Bowler.Id}, {s.Position}, {s.Bowled}, {s.IsFinalist}, {s.Position}, NULL)
						""");
				}
			}
		}

		// A stage that only had Stale to clear keeps its status and timestamps.
		var updated = change.Recomputes
			? await Database.ExecuteSqlAsync($"""
				UPDATE app.series_stages
				SET status = {Computed}, computed_at_utc = now(), official_at_utc = NULL, is_stale = FALSE,
				    squad_id = {change.SquadId}
				WHERE id = {stage.DbId}
				""")
			: await Database.ExecuteSqlAsync($"UPDATE app.series_stages SET is_stale = FALSE WHERE id = {stage.DbId}");

		if (updated != 1)
			throw new InvalidOperationException($"{stage.Label}: expected to update 1 stage row, updated {updated}. Nothing was committed.");
	}

	var versioned = await Database.ExecuteSqlAsync(
		$"UPDATE app.series SET version = version + 1 WHERE id = {plan.Series.DbId} AND version = {plan.Series.Version}");

	if (versioned != 1)
		throw new InvalidOperationException("The Series changed while this ran. Nothing was committed.");
}

#endregion

#region Types

// The SqlQuery row types must be public and unsealed: the data context creates lazy-loading proxies for them.
public class SeriesRow
{
	public int DbId { get; init; }
	public string Name { get; init; }
	public int PointsListStatus { get; init; }
	public bool PointsListIsStale { get; init; }
	public int Version { get; init; }
	public int? FinalistCount { get; init; }
	public int PayoutCount { get; init; }
}

public class StageRow
{
	public int DbId { get; init; }
	public int Order { get; init; }
	public int Kind { get; init; }
	public int Status { get; init; }
	public int? AdvancingCount { get; init; }
	public string TournamentId { get; init; }
	public string TournamentName { get; init; }
	public DateOnly? SquadDate { get; init; }
	public TimeOnly? SquadStartTime { get; init; }
	public string? SquadId { get; init; }     // null until the stage has resolved its squad
	public bool IsStale { get; init; }
	public int? TournamentLegacyId { get; init; }

	public string Label => $"Stage {Order} ({TournamentName})";
}

public class SquadRow
{
	public string Id { get; init; }
	public int? LegacyId { get; init; }
	public DateTime EasternStart { get; init; }
}

public class BowlerRow
{
	public string Id { get; init; }
	public int? LegacyId { get; init; }
	public string Name { get; init; }
	public string FirstName { get; init; }
	public string LastName { get; init; }
	public string? Suffix { get; init; }
}

public class OutcomeRow
{
	public string BowlerId { get; init; }
	public int? BlockTotal { get; init; }
	public bool Advanced { get; init; }
}

public class ResultRow
{
	public string BowlerId { get; init; }
	public int? Place { get; init; }
}

public class PositionRow
{
	public string BowlerId { get; init; }
	public int ComputedPosition { get; init; }
	public bool Bowled { get; init; }
}

record LegacyRecord(int BowlerId, int Score, int Games, int HighGame);

record RoundSource(StageRow Stage, SquadRow Squad, IReadOnlyList<LegacyRecord> Records, List<OutcomeRow> Stored);

// Places: by website bowler id, one entry per result row, simulated places included.
record PlacementSource(
	StageRow Stage, Dictionary<string, int?> Places, List<SimulatedPlace> Simulated,
	IReadOnlyList<LegacyRecord> Records, Dictionary<int, Elimination> MatchPlay, List<PositionRow> Stored)
{
	public List<SimulatedPlace> Fills => Simulated.Where(s => s.HasResultRow && s.PlaceNow != s.Place).ToList();
}

record Elimination(int Round, int Score);

record SimulatedPlace(
	int Place, int LegacyBowlerId, string? BowlerId, string? Name, int? Block, int? HighGame, int? PlaceNow, bool HasResultRow,
	bool MissingMatchPlayPlace);

record LoadPlan(SeriesRow Series, List<BowlerRow> Field, Dictionary<int, BowlerRow> WebsiteBowlers, List<RoundSource> Sources, PlacementSource Placement);

record Standing(int Position, BowlerRow Bowler, int? Place, Elimination? Lost, int? QualifyingBlock, bool Bowled, bool? IsFinalist);

// Round is set for a Survivor stage, Standings for the Placement stage.
record StageChange(StageRow Stage, bool SameRows, bool SquadChanged, string? SquadId, Round Round, List<Standing> Standings)
{
	public bool ResetsOfficial => Stage.Status == 2;
	public bool Recomputes => Stage.Status != 1 || !SameRows || SquadChanged;
	public bool Writes => Recomputes || Stage.IsStale;

	public string Action => this switch
	{
		{ ResetsOfficial: true } => SameRows ? "Reset Official to Computed (same rows)" : "Reset Official to Computed, replace rows",
		{ Recomputes: true } => SameRows ? "Mark Computed" : "Replace rows",
		{ Writes: true } => "Clear Stale",
		_ => "No change"
	};
}

record Outcome(BowlerRow Bowler, int? BlockTotal, bool Advanced);

record IgnoredRecord(int LegacyBowlerId, int Score, int Games, string Reason);

record Round(RoundSource Source, List<Outcome> Outcomes, List<IgnoredRecord> Ignored, int BowledCount, int AdvancingCount);

#endregion
