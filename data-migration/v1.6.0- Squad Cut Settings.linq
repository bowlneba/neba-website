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
  <Namespace>System.Threading.Tasks</Namespace>
</Query>

using Microsoft.Data.SqlClient;

// One-time: copies each linked tournament's games per squad and squad cut ratio from the Software
// (docs/plans/squad-scores.md, #311). Restates Neba.Api's LegacySquadSettings, which keeps them current from then on;
// this script cannot reference Neba.Api.
//
// - A value below 1 in the Software means none, and is stored as null. So is a ratio over 99.9.
// - Commit = false is a dry run. One SaveChanges, so a commit is all or nothing.
// - Safe to run again.

/// <summary>Set to true to write. False is a dry run.</summary>
const bool Commit = false;

async Task Main()
{
	(Commit ? "COMMIT - squad cut settings will be written." : "DRY RUN - nothing will be written.").Dump("Mode");

	var table = await QuerySoftwareDatabaseAsync("select Id, GamesPerSquad, CutRatio from dbo.Tournaments");
	var software = table.AsEnumerable().ToDictionary(
		r => r.Field<int>("Id"),
		r => (Games: r.Field<int>("GamesPerSquad"), Ratio: r.Field<decimal>("CutRatio")));

	var linked = Tournaments.Where(t => t.LegacyId != null).ToList();

	foreach (var t in linked.Where(t => software.ContainsKey(t.LegacyId!.Value)))
	{
		var (games, ratio) = software[t.LegacyId!.Value];
		t.GamesPerSquad = games >= 1 ? (short)games : null;
		t.SquadCutRatio = ratio >= 1 && ratio <= 99.9m ? ratio : null;
	}

	linked.Select(t => new { t.Name, t.LegacyId, t.GamesPerSquad, t.SquadCutRatio }).Dump("Linked tournaments", 1);
	linked.Where(t => !software.ContainsKey(t.LegacyId!.Value)).Select(t => t.Name).Dump("Not in the software");

	if (Commit)
	{
		await SaveChangesAsync();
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
