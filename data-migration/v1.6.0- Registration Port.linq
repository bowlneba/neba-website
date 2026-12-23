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
  <NuGetReference>Ulid</NuGetReference>
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

using Microsoft.Data.SqlClient;

// One-time port of the Software's check-ins (dbo.CheckIns) into the website (app.registrations).
//
// The rules restate Neba.Api's LegacyRegistrationMapping and RegistrationSyncJob
// (docs/plans/registrations-from-software.md); this script cannot reference Neba.Api.
//
// - Paid = 1 => Paid, else Reserved. Lane "12A" or "12AA", lanes 1 to 99 => number and letters; anything else => no lane, reported.
// - Squads, bowlers and memberships are matched by LegacyId. A check-in with no squad or bowler is not loaded.
//   A membership that is not on the website leaves the link empty and is reported.
// - A bowler has one registration per squad. Two check-ins for one place stop a commit until SkippedCheckIns
//   names the ones to leave out.
// - Safe to run again: a check-in whose LegacyId is already there is skipped. It never updates or deletes.
// - Commit = false is a dry run. One SaveChanges, so a commit is all or nothing.
//
// Order at release: deploy the website, run this script, then release the Software change.
// The dumps show bowler names. Do not commit this script with its output.

/// <summary>
/// Set to true to write to Registrations. False is a dry run (validate + dump only).
/// </summary>
const bool Commit = false;

/// <summary>
/// Duplicate check-ins to leave out, by Software id. Filled in by the product owner from the dry run.
/// </summary>
static readonly HashSet<int> SkippedCheckIns = [];

async Task Main()
{
	(Commit ? "COMMIT - registrations will be written." : "DRY RUN - nothing will be written.").Dump("Mode");

	var squads = Squads.Where(s => s.LegacyId != null).ToDictionary(s => s.LegacyId!.Value, s => s.DomainId);
	var bowlers = Bowlers.Where(b => b.LegacyId != null).ToDictionary(b => b.LegacyId!.Value, b => b.DomainId);
	var memberships = BowlerMemberships.Where(m => m.LegacyId != null).ToDictionary(m => m.LegacyId!.Value, m => m.DomainId);

	var existing = Registrations.Select(r => new { r.LegacyId, r.SquadId, r.BowlerId, r.Status }).ToList();
	var loadedIds = existing.Where(r => r.LegacyId != null).Select(r => r.LegacyId!.Value).ToHashSet();
	var takenPlaces = existing.Select(r => (r.SquadId, r.BowlerId)).ToHashSet();

	var checkIns = await GetCheckInsAsync();

	// Deleted in the Software since an earlier run. This script never deletes; see docs/go-live/v1.6.0.md.
	// Completing a tournament removes its unpaid check-ins, and the website keeps those, so they are left out.
	var softwareIds = checkIns.Select(c => c.Id).ToHashSet();
	var softwareSquads = await GetSoftwareSquadsAsync();
	var tournamentBySquad = softwareSquads
		.Where(s => squads.ContainsKey(s.SquadId))
		.ToDictionary(s => squads[s.SquadId], s => s);

	existing
		.Where(r => r.LegacyId != null && !softwareIds.Contains(r.LegacyId.Value))
		.Select(r => new { r.LegacyId, r.Status, Tournament = tournamentBySquad.GetValueOrDefault(r.SquadId) })
		.Where(r => !(r.Status == 0 && r.Tournament?.Completed == true))
		.OrderBy(r => r.LegacyId)
		.Select(r => new { CheckInId = r.LegacyId, Paid = r.Status == 1, r.Tournament?.TournamentName })
		.Dump("Deleted in the Software: remove these from the website");

	var alreadyLoaded = new List<CheckIn>();
	var skippedByOwner = new List<CheckIn>();
	var noSquad = new List<CheckIn>();
	var noBowler = new List<CheckIn>();
	var candidates = new List<Mapped>();

	foreach (var row in checkIns)
	{
		if (loadedIds.Contains(row.Id))
		{
			alreadyLoaded.Add(row);
		}
		else if (SkippedCheckIns.Contains(row.Id))
		{
			skippedByOwner.Add(row);
		}
		else if (!squads.TryGetValue(row.SquadId, out var squadId))
		{
			noSquad.Add(row);
		}
		else if (!bowlers.TryGetValue(row.BowlerId, out var bowlerId))
		{
			noBowler.Add(row);
		}
		else
		{
			var membershipId = row.MembershipId is { } id ? memberships.GetValueOrDefault(id) : null;
			candidates.Add(new Mapped(row, squadId, bowlerId, ReadLane(row.Assignment), membershipId));
		}
	}

	// Two check-ins for one place, or one whose place the website already filled from another check-in.
	var duplicates = candidates
		.GroupBy(m => (m.SquadId, m.BowlerId))
		.Where(g => g.Count() > 1 || takenPlaces.Contains(g.Key))
		.SelectMany(g => g)
		.ToList();

	var toInsert = candidates.Except(duplicates).ToList();

	new
	{
		CheckIns = checkIns.Count,
		ToInsert = toInsert.Count,
		AlreadyLoaded = alreadyLoaded.Count,
		SkippedByOwner = skippedByOwner.Count,
		NoSquad = noSquad.Count,
		NoBowler = noBowler.Count,
		Duplicates = duplicates.Count,
		Reconciles = checkIns.Count == toInsert.Count + alreadyLoaded.Count + skippedByOwner.Count
			+ noSquad.Count + noBowler.Count + duplicates.Count,

		Paid = toInsert.Count(m => m.Row.Paid),
		Reserved = toInsert.Count(m => !m.Row.Paid),
		ReservedInCompletedTournaments = toInsert.Count(m => !m.Row.Paid && m.Row.TournamentCompleted),
		LinkedToMembership = toInsert.Count(m => m.MembershipId is not null),
		MembershipNotOnWebsite = toInsert.Count(m => m.Row.MembershipId is not null && m.MembershipId is null),
		UnreadableLane = toInsert.Count(m => m.Lane is null)
	}.Dump("Summary");

	duplicates.Select(m => m.Row).OrderBy(r => r.SquadId).ThenBy(r => r.BowlerId)
		.Dump("Duplicates: same bowler, same squad. List the ones to leave out in SkippedCheckIns");

	noSquad.GroupBy(r => new { r.TournamentId, r.TournamentName, r.SquadId })
		.Select(g => new { g.Key.TournamentId, g.Key.TournamentName, g.Key.SquadId, CheckIns = g.Count() })
		.Dump("Squads not on the website");

	noBowler.Dump("Bowlers not on the website");
	toInsert.Where(m => m.Lane is null).Select(m => m.Row).Dump("Lanes that could not be read (loaded with no lane)");
	toInsert.Where(m => m.Row.MembershipId is not null && m.MembershipId is null).Select(m => m.Row)
		.Dump("Memberships not on the website (loaded with no link)");
	toInsert.Where(m => !m.Row.Paid && m.Row.TournamentCompleted).Select(m => m.Row)
		.Dump("Unpaid check-ins in completed tournaments");

	// This is each finished tournament's entry count on the 1099 Pay page.
	toInsert.Where(m => m.Row.Paid)
		.GroupBy(m => new { m.Row.TournamentId, m.Row.TournamentName })
		.Select(g => new { g.Key.TournamentId, g.Key.TournamentName, PaidBowlers = g.Count() })
		.OrderByDescending(x => x.TournamentId)
		.Dump("Paid bowlers by tournament", 1);

	toInsert.TakeLast(25).Dump("Most recent rows to insert", 1);

	if (!Commit)
	{
		return;
	}

	if (duplicates.Count > 0)
	{
		throw new InvalidOperationException($"{duplicates.Count} check-ins share a place. Add the ones to leave out to SkippedCheckIns.");
	}

	Registrations.AddRange(toInsert.Select(m => new Registrations
	{
		DomainId = Guid.AsDomainId(),
		SquadId = m.SquadId,
		BowlerId = m.BowlerId,
		Status = m.Row.Paid ? 1 : 0,
		LaneNumber = m.Lane?.Number,
		SpotLetter = m.Lane?.Letter,
		BowlerMembershipId = m.MembershipId,
		LegacyId = m.Row.Id
	}));

	await SaveChangesAsync();

	new { Inserted = toInsert.Count, TotalOnWebsite = Registrations.Count() }.Dump("Write result");
}

record CheckIn(
	int Id, int BowlerId, string BowlerName, int SquadId, int? TournamentId, string? TournamentName,
	bool TournamentCompleted, bool Paid, string? Assignment, int? MembershipId);

record SoftwareSquad(int SquadId, string TournamentName, bool Completed);

record Lane(short Number, string Letter);

record Mapped(CheckIn Row, string SquadId, string BowlerId, Lane? Lane, string? MembershipId);

static readonly Regex LanePattern = new(@"\A(?<lane>[0-9]{1,2})(?<spot>[A-Za-z]{1,2})\z");

static Lane? ReadLane(string? assignment)
{
	var match = LanePattern.Match(assignment?.Trim() ?? "");

	return match.Success && short.Parse(match.Groups["lane"].Value) is > 0 and var number
		? new Lane(number, match.Groups["spot"].Value.ToUpperInvariant())
		: null;
}

async Task<List<CheckIn>> GetCheckInsAsync()
{
	var table = await QuerySoftwareDatabaseAsync("""
		select c.Id, c.BowlerId, concat(b.FirstName, ' ', b.LastName) as BowlerName, c.SquadId,
			t.Id as TournamentId, t.Name as TournamentName, cast(isnull(t.Completed, 0) as bit) as TournamentCompleted,
			c.Paid, c.Assignment, c.MembershipDue_Id
		from dbo.CheckIns c
		join dbo.Bowlers b on b.Id = c.BowlerId
		left join (
			select Id, TournamentId from dbo.Squads_SinglesSquad
			union all
			select Id, TournamentId from dbo.Squads_TeamSquad
		) s on s.Id = c.SquadId
		left join dbo.Tournaments t on t.Id = s.TournamentId
		order by c.Id
		""");

	return [.. table.AsEnumerable().Select(r => new CheckIn(
		r.Field<int>("Id"),
		r.Field<int>("BowlerId"),
		r.Field<string>("BowlerName")!,
		r.Field<int>("SquadId"),
		r.Field<int?>("TournamentId"),
		r.Field<string>("TournamentName"),
		r.Field<bool>("TournamentCompleted"),
		r.Field<bool>("Paid"),
		r.Field<string>("Assignment"),
		r.Field<int?>("MembershipDue_Id")))];
}

async Task<List<SoftwareSquad>> GetSoftwareSquadsAsync()
{
	var table = await QuerySoftwareDatabaseAsync("""
		select s.Id, t.Name, cast(isnull(t.Completed, 0) as bit) as Completed
		from (
			select Id, TournamentId from dbo.Squads_SinglesSquad
			union all
			select Id, TournamentId from dbo.Squads_TeamSquad
		) s
		join dbo.Tournaments t on t.Id = s.TournamentId
		""");

	return [.. table.AsEnumerable().Select(r => new SoftwareSquad(
		r.Field<int>("Id"),
		r.Field<string>("Name")!,
		r.Field<bool>("Completed")))];
}

// You can define other methods, fields, classes and namespaces here
static class IdExtensions
{
	extension(Guid)
	{
		public static Ulid AsUlid()
		{
			return new Ulid(Guid.NewGuid());
		}

		public static string AsDomainId()
		{
			return Guid.AsUlid().ToString();
		}
	}
}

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
