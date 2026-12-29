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
  <Namespace>System.Net.Http</Namespace>
  <Namespace>System.Net.Http.Json</Namespace>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

using Microsoft.Data.SqlClient;

// Read only: compares the website's squad cuts with the Software's (docs/plans/squad-scores.md, #311).
//
// For every linked tournament of a type that shows squad scores, with a squad cut ratio and qualifying stats in the
// Software, it works out each squad's cut from the Software's scores and compares the cut score and the advancing names
// with what GET /tournaments/{id}/squad-scores returns. Writes nothing. The output shows bowler names.
//
// Unlike the Software, each squad is cut on its own: a bowler who advanced earlier still takes a spot.
//
// A paid bowler with no scores counts as an entry on the website, so the website's no-score rows count here too.
//
// A dumped squad is a bug unless the website has no scores for it or nobody there has every game, or it has a
// did-not-finish or unmatched bowler.
//
// Point the saved connection and BaseUrl at the same environment.

const string BaseUrl = "https://api.bowlneba.com";

// TournamentType values that show squad scores: Singles, Non-Champions, Senior, Women, Senior / Women.
static readonly int[] ShownTypes = [100, 101, 106, 107, 112];

async Task Main()
{
	var rows = await GetQualifyingAsync();
	var byTournament = rows.ToLookup(r => r.TournamentId);

	var tournaments = Tournaments.Where(t => t.LegacyId != null).ToList()
		.Where(t => ShownTypes.Contains(t.TournamentType))
		.OrderBy(t => t.StartDate)
		.ToList();

	var squadIds = Squads.Where(s => s.LegacyId != null).ToList()
		.ToDictionary(s => s.LegacyId!.Value, s => s.DomainId);

	var names = Bowlers.Where(b => b.LegacyId != null).ToList()
		.ToDictionary(b => b.LegacyId!.Value, b => DisplayName(b.FirstName, b.Nickname, b.LastName, b.Suffix));

	using var http = new HttpClient { BaseAddress = new Uri(BaseUrl) };

	var differences = new List<object>();
	var unmatched = new SortedSet<int>();
	var missingSquads = new List<object>();
	var compared = 0;

	foreach (var tournament in tournaments)
	{
		var stats = byTournament[tournament.LegacyId!.Value].ToList();

		if (stats.Count == 0 || stats[0].CutRatio < 1)
		{
			continue;
		}

		var response = await http.GetFromJsonAsync<ScoresAnswer>($"tournaments/{tournament.DomainId}/squad-scores");
		var website = response!.Squads.ToDictionary(s => s.SquadId);

		foreach (var squad in stats.GroupBy(r => (r.BowlingDate, r.SquadId)).OrderBy(g => g.Key))
		{
			var ranked = squad
				.OrderByDescending(r => r.Games)
				.ThenByDescending(r => r.Score)
				.ThenByDescending(r => r.HighGame)
				.ToList();

			var noWebsiteBowler = squad.Where(r => !names.ContainsKey(r.BowlerId)).Select(r => r.BowlerId).ToList();
			unmatched.UnionWith(noWebsiteBowler);

			if (!squadIds.TryGetValue(squad.Key.SquadId, out var squadId) || !website.TryGetValue(squadId, out var shown))
			{
				missingSquads.Add(new { tournament.Name, LegacySquadId = squad.Key.SquadId, squad.Key.BowlingDate });
				continue;
			}

			compared++;

			var didNotFinish = shown.DidNotFinish.Count(r => r.Games.Any(g => g is not null));
			var noScoreNames = shown.DidNotFinish.Where(r => r.Games.All(g => g is null)).Select(r => r.BowlerName).ToList();
			var noScore = noScoreNames.Count;

			// The website's rule on the Software's scores. A no-score bowler the Software did score is counted once.
			var scoredNames = squad.Select(r => names.GetValueOrDefault(r.BowlerId, $"Software bowler {r.BowlerId}"));
			var entries = squad.Count() + noScoreNames.Except(scoredNames).Count();
			var spots = Math.Max((int)decimal.Floor(entries / squad.First().CutRatio), 1);
			var cut = ranked[Math.Min(spots, ranked.Count) - 1].Score;
			var advancing = ranked.Where(r => r.Score >= cut).Select(r => r.BowlerId).ToList();

			// With nothing, or with nobody complete, the website gives no cut and lists nobody as not finished.
			var noScores = shown.Finished.Concat(shown.DidNotFinish).All(r => r.Games.All(g => g is null));
			var partly = !noScores && shown.CutScore is null && shown.Finished.Count > 0
				&& shown.Finished.All(r => r.Games.Any(g => g is null));

			var explained = noScores || partly || didNotFinish + noWebsiteBowler.Count > 0;

			var softwareNames = advancing.Select(id => names.GetValueOrDefault(id, $"Software bowler {id}")).Order().ToList();
			var websiteNames = shown.Finished.Where(r => r.Advances).Select(r => r.BowlerName).Order().ToList();

			if (cut == shown.CutScore && softwareNames.SequenceEqual(websiteNames))
			{
				continue;
			}

			differences.Add(new
			{
				tournament.Name,
				squad.Key.BowlingDate,
				LegacySquadId = squad.Key.SquadId,
				SoftwareCut = cut,
				WebsiteCut = shown.CutScore,
				OnlySoftware = string.Join(", ", softwareNames.Except(websiteNames)),
				OnlyWebsite = string.Join(", ", websiteNames.Except(softwareNames)),
				DidNotFinish = didNotFinish,
				NoScore = noScore,
				Unmatched = noWebsiteBowler.Count,
				Verdict = noScores ? "No scores on the website"
					: partly ? "Nobody has every game on the website"
					: explained ? "Explain from the counts"
					: "BUG"
			});
		}
	}

	new { SquadsCompared = compared, Different = differences.Count }.Dump("Summary");
	differences.Dump("Squads that differ", 1);
	missingSquads.Dump("Software squads the website does not show");
	unmatched.Dump("Software bowler IDs with no website bowler");
}

// As Neba.Api's Name.ToDisplayName.
static string DisplayName(string first, string? nickname, string last, string? suffix)
{
	var given = string.IsNullOrWhiteSpace(nickname) ? first : nickname;

	if (suffix is null)
	{
		return $"{given} {last}";
	}

	var ending = suffix.TrimEnd('.');

	return $"{given} {last}, {(ending is "Jr" or "Sr" ? $"{ending}." : ending)}";
}

async Task<List<Qualifying>> GetQualifyingAsync()
{
	var table = await QuerySoftwareDatabaseAsync("""
		select st.TournamentId, t.CutRatio, q.SquadId, sq.BowlingDate, st.BowlerId, q.Score, q.Games, q.HighGame
		from dbo.Stats_QualifyingStats q
		join dbo.Stats st on st.Id = q.Id
		join dbo.Squads sq on sq.Id = q.SquadId
		join dbo.Tournaments t on t.Id = st.TournamentId
		""");

	return [.. table.AsEnumerable().Select(r => new Qualifying(
		r.Field<int>("TournamentId"),
		r.Field<decimal>("CutRatio"),
		r.Field<int>("SquadId"),
		r.Field<DateTime>("BowlingDate"),
		r.Field<int>("BowlerId"),
		r.Field<int>("Score"),
		r.Field<int>("Games"),
		r.Field<int>("HighGame")))];
}

record Qualifying(
	int TournamentId, decimal CutRatio, int SquadId, DateTime BowlingDate, int BowlerId, int Score, int Games, int HighGame);

record ScoresAnswer(List<AnswerSquad> Squads);

record AnswerSquad(string SquadId, int? CutScore, List<AnswerRow> Finished, List<AnswerRow> DidNotFinish);

record AnswerRow(string BowlerName, List<int?> Games, bool Advances);

#region Database Queries

public async Task<DataTable> QuerySoftwareDatabaseAsync(string query)
	=> await QueryDatabaseAsync(Util.GetPassword("nebamgmtv3.connectionstring"), query);

private async Task<DataTable> QueryDatabaseAsync(string connectionString, string query)
{
	using SqlConnection websiteConnection = new(connectionString);

	await websiteConnection.OpenAsync();

	using SqlCommand command = new(query, websiteConnection);
	SqlDataAdapter sqlDataAdapter = new(command);

	DataTable dataTable = new();
	await Task.Run(() => sqlDataAdapter.Fill(dataTable));

	return dataTable;
}

#endregion
