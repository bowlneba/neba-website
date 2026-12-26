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
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

// One-time: gives existing tournaments their starting side cuts (docs/plans/tournament-portal-side-cuts.md, #377).
//
// Restates Neba.Api's StartingSideCuts (which type gets which side cut, at which priority, at 1 in 7); this script
// cannot reference Neba.Api.
//
// - Takes tournaments that are not Cancelled and either start in 2026, or are still Scheduled and already linked
//   to the management software (LegacyId set), whatever their year: their first link has passed.
// - Skips a tournament that already has a side cut, and a type that starts with none (team types among them).
// - Commit = false is a dry run. One SaveChanges, so a commit is all or nothing.
//
// Run once, right after the deploy. A later run also fills any tournament in scope that staff have since emptied.

/// <summary>
/// Set to true to write to TournamentSideCuts. False is a dry run (validate + dump only).
/// </summary>
const bool Commit = false;

const int Ratio = 7;

// TournamentStatus values.
const int Scheduled = 0;
const int Cancelled = 3;

// Keyed by TournamentType value: the side cuts' names and priorities.
static readonly (string Name, int Priority)[] AllSeparate = [("Women", 1), ("Super Senior", 2), ("Senior", 3)];
static readonly (string Name, int Priority)[] AllCombined = [("Women", 1), ("Super Senior", 1), ("Senior", 1)];
static readonly (string Name, int Priority)[] NoSenior = [("Women", 1), ("Super Senior", 2)];

static readonly Dictionary<int, (string Name, int Priority)[]> StartingSideCuts = new()
{
	[100] = AllSeparate,                             // Singles
	[101] = AllSeparate,                             // Non-Champions
	[102] = AllSeparate,                             // Tournament of Champions
	[103] = AllCombined,                             // Invitational
	[104] = AllCombined,                             // Masters
	[106] = NoSenior,                                // Senior
	[107] = [("Super Senior", 1), ("Senior", 2)],    // Women
	[112] = NoSenior                                 // Senior / Women
};

async Task Main()
{
	(Commit ? "COMMIT - side cuts will be written." : "DRY RUN - nothing will be written.").Dump("Mode");

	// As the website does, leave an inactive side cut out.
	var sideCutIds = SideCuts.Where(s => s.Active).ToList().ToDictionary(s => s.Name, s => s.DomainId);

	var missing = StartingSideCuts.Values.SelectMany(v => v).Select(v => v.Name).Distinct()
		.Where(name => !sideCutIds.ContainsKey(name))
		.ToList();

	if (missing.Count > 0)
	{
		throw new InvalidOperationException($"No active side cut named {string.Join(", ", missing)}. Nothing was written.");
	}

	var hasSideCuts = TournamentSideCuts.Select(s => s.TournamentId).Distinct().ToHashSet();

	var inScope = Tournaments.ToList()
		.Where(t => t.Status != Cancelled
			&& (t.StartDate.Year == 2026 || (t.Status == Scheduled && t.LegacyId != null)))
		.OrderBy(t => t.StartDate)
		.ThenBy(t => t.Name)
		.ToList();

	var toWrite = inScope
		.Where(t => !hasSideCuts.Contains(t.Id) && StartingSideCuts.ContainsKey(t.TournamentType))
		.ToList();

	toWrite
		.Select(t => new
		{
			t.Name,
			t.StartDate,
			SideCuts = string.Join(", ", StartingSideCuts[t.TournamentType].Select(s => $"{s.Name} {s.Priority}"))
		})
		.Dump("To be written (name and priority, each 1 in 7)", 1);

	inScope
		.Where(t => !toWrite.Contains(t))
		.Select(t => new
		{
			t.Name,
			t.StartDate,
			Reason = hasSideCuts.Contains(t.Id) ? "Already has side cuts" : "Its type starts with none"
		})
		.Dump("Skipped", 1);

	if (!Commit)
	{
		return;
	}

	TournamentSideCuts.AddRange(toWrite.SelectMany(t => StartingSideCuts[t.TournamentType]
		.Select(s => new TournamentSideCuts
		{
			TournamentId = t.Id,
			SideCutId = sideCutIds[s.Name],
			Priority = s.Priority,
			Ratio = Ratio
		})));

	await SaveChangesAsync();

	new { Tournaments = toWrite.Count, RowsOnWebsite = TournamentSideCuts.Count() }.Dump("Write result");
}
