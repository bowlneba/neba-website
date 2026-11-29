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
  <NuGetReference>Microsoft.Data.SqlClient</NuGetReference>
  <Namespace>Microsoft.Data.SqlClient</Namespace>
  <Namespace>Microsoft.EntityFrameworkCore</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

// Loads every Survivor Round of ONE pre-2026 Series into the website database, as if the website had calculated them.
// Scores come from the legacy Software database. Squads and bowlers match on legacy ids only, never on names.
// The rounds are saved as Computed. Qualifying entries, the point list, the Placement Round, prizes, payouts and
// squad scores are not touched.
// The last output lists the bowlers advancing to the Placement Round, by last name then first name.
//
// Run only after steps 1 to 4 of docs/plans/series-points-list.md#the-pre-2026-load.
// The calculation is a copy of src/Neba.Api/Features/Series/Domain/SurvivorComputation.cs.

string _seriesId = "01M8HMC29KFJSBMHEJ8CG74M3E";     // series.domain_id, the id in the website URL. Blank prompts for it.
bool _commit = false;      // false: check and dump only
bool _replace = false;     // true: overwrite the outcome rows a Survivor stage already has

// Stored values of StageKind and StageStatus.
const int Qualifying = 1, Survivor = 2, Placement = 3;
const int Computed = 1, Official = 2;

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
	Report(plan, rounds);

	if (!_commit)
	{
		"Check only: nothing was written. Set _commit = true to write these rows.".Dump();
		DumpPlacementBowlers(rounds);
		return;
	}

	await WriteAsync(plan, rounds);
	await transaction.CommitAsync();

	$"Committed {rounds.Count} Survivor Round(s) of {plan.Series.Name}.".Dump();
	new[]
	{
		"1. Restart the API (it caches these reads).",
		"2. Mark each Survivor Round official on the website, in order.",
		"3. NEVER use Recompute on a Survivor Round, a Qualifying tournament or the point list of this Series. " +
			"The website has no game scores for these squads, so a round cannot be calculated again and turns Stale.",
		"A change to a Survivor Round's tournament, squads or results can also turn these rounds Stale, and a Stale Computed " +
			"round cannot be marked official. Running this query again with _replace = true clears that."
	}.Dump("Next steps");

	DumpPlacementBowlers(rounds);
}

#region Read and check

async Task<LoadPlan> ReadAndCheckAsync(string seriesId, List<string> failures)
{
	var series = (await Database.SqlQuery<SeriesRow>($"""
		SELECT id AS "DbId", name AS "Name", points_list_status AS "PointsListStatus",
		       points_list_is_stale AS "PointsListIsStale", version AS "Version"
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
		       (SELECT count(*)::int FROM app.series_survivor_outcomes o WHERE o.series_stage_id = st.id) AS "OutcomeCount"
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

	foreach (var stage in stages.Where(s => s.Kind == Placement && s.Status == Official))
		failures.Add($"{stage.Label}: the Placement stage is Official.");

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

	var websiteLegacyBowlerIds = (await Database.SqlQuery<BowlerRow>($"""
		SELECT domain_id AS "Id", legacy_id AS "LegacyId",
		       concat_ws(' ', first_name, last_name, suffix) AS "Name",
		       first_name AS "FirstName", last_name AS "LastName", suffix AS "Suffix"
		FROM app.bowlers
		WHERE legacy_id IS NOT NULL
		""").ToListAsync()).Select(b => b.LegacyId.Value).ToHashSet();

	var sources = new List<RoundSource>();

	foreach (var stage in survivorStages)
	{
		if (stage.OutcomeCount > 0 && !_replace)
			failures.Add($"{stage.Label}: already has {stage.OutcomeCount} outcome row(s). Set _replace = true to overwrite them.");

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

		sources.Add(new RoundSource(stage, squad, records));
	}

	return new LoadPlan(series, field, websiteLegacyBowlerIds, sources);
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

async Task<IReadOnlyList<LegacyRecord>> ReadLegacyRecordsAsync(int squadLegacyId)
{
	using SqlConnection connection = new(Util.GetPassword("nebamgmtv3.connectionstring"));
	await connection.OpenAsync();

	using SqlCommand command = new("""
		SELECT s.BowlerId, q.Score, q.Games, q.HighGame
		FROM Stats s
		INNER JOIN Stats_QualifyingStats q ON s.Id = q.Id
		WHERE q.SquadId = @squadLegacyId
		""", connection);
	command.Parameters.Add("@squadLegacyId", SqlDbType.Int).Value = squadLegacyId;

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
				plan.WebsiteLegacyBowlerIds.Contains(r.BowlerId) ? "Not in the field for this round" : "Matches no website bowler"))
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
	new { plan.Series.Name, plan.Series.Version, FieldSize = plan.Field.Count, SurvivorRounds = rounds.Count, Commit = _commit, Replace = _replace }
		.Dump("Series");

	if (plan.Series.PointsListIsStale)
		"WARNING: the point list is marked Stale. Check it before committing.".Dump();

	if (plan.Field.Count == 0)
		"WARNING: the Series Field is empty, so no outcome rows would be written.".Dump();

	foreach (var round in rounds)
	{
		var (stage, squad, _) = round.Source;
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

		if (stage.Status == Official)
			$"WARNING: {stage.Label} is Official now. Committing resets it to Computed.".Dump();

		if (round.AdvancingCount != stage.AdvancingCount)
			$"NOTE: {stage.Label} advances {round.AdvancingCount}, but advancing_count is {stage.AdvancingCount}.".Dump();

		round.Outcomes
			.Select(o => new { Bowler = o.Bowler.Name, BowlerId = o.Bowler.Id, LegacyId = o.Bowler.LegacyId, o.BlockTotal, o.Advanced })
			.Dump($"Rows to write: {stage.Label}", noTotals: true);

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

#region Write

async Task WriteAsync(LoadPlan plan, List<Round> rounds)
{
	foreach (var round in rounds)
	{
		var stage = round.Source.Stage;

		if (_replace)
			await Database.ExecuteSqlAsync($"DELETE FROM app.series_survivor_outcomes WHERE series_stage_id = {stage.DbId}");

		foreach (var outcome in round.Outcomes)
		{
			await Database.ExecuteSqlAsync($"""
				INSERT INTO app.series_survivor_outcomes (series_stage_id, bowler_id, block_total, advanced)
				VALUES ({stage.DbId}, {outcome.Bowler.Id}, {outcome.BlockTotal}, {outcome.Advanced})
				""");
		}

		var updated = await Database.ExecuteSqlAsync($"""
			UPDATE app.series_stages
			SET status = {Computed}, computed_at_utc = now(), official_at_utc = NULL, is_stale = FALSE,
			    squad_id = {round.Source.Squad.Id}
			WHERE id = {stage.DbId}
			""");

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
	public int OutcomeCount { get; init; }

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

record LegacyRecord(int BowlerId, int Score, int Games, int HighGame);

record RoundSource(StageRow Stage, SquadRow Squad, IReadOnlyList<LegacyRecord> Records);

record LoadPlan(SeriesRow Series, List<BowlerRow> Field, HashSet<int> WebsiteLegacyBowlerIds, List<RoundSource> Sources);

record Outcome(BowlerRow Bowler, int? BlockTotal, bool Advanced);

record IgnoredRecord(int LegacyBowlerId, int Score, int Games, string Reason);

record Round(RoundSource Source, List<Outcome> Outcomes, List<IgnoredRecord> Ignored, int BowledCount, int AdvancingCount);

#endregion
