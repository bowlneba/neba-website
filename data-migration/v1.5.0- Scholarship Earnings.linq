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
</Query>

// v1.5.0: marks prize money won by a bowler under 18 as scholarship (app.tournament_results.is_scholarship).
//
// - Tournaments from the 2019 through 2026 seasons.
// - Under 18 on the tournament's end date. (The website's own rule, TournamentResult.AllowsScholarship, is
//   "under 18 on January 1 of the tax year". Anyone who passes this script's rule also passes that one.)
// - Only results with prize money: the website refuses a scholarship mark on a prize of zero.
// - Only ever sets the flag to true; never clears it.
// - Do not run again after staff start unticking marks: a rerun marks those prizes again.
// - 2019-2025 results held only in historical.tournament_results cannot be marked: that table has no flag.
// - Commit = false is a dry run: everything is listed, nothing is written.
//   Single SaveChanges, so a commit is all-or-nothing.

/// <summary>Set to true to write. False is a dry run.</summary>
const bool Commit = false;

const int FirstSeasonYear = 2019;
const int LastSeasonYear = 2026;
const int AdultAge = 18;

void Main()
{
	(Commit ? "COMMIT - changes will be written." : "DRY RUN - nothing will be written.").Dump("Mode");

	var from = new DateOnly(FirstSeasonYear, 1, 1);
	var to = new DateOnly(LastSeasonYear, 12, 31);

	// Tracked, so a commit can update them.
	var results = App_TournamentResults
		.Include(r => r.Bowler)
		.Include(r => r.Tournament)
		.Where(r => r.PrizeMoney > 0 && r.Tournament.EndDate >= from && r.Tournament.EndDate <= to)
		.OrderBy(r => r.Tournament.EndDate)
		.ThenBy(r => r.Bowler.LastName)
		.ThenBy(r => r.Bowler.FirstName)
		.ToList();

	var minors = results
		.Where(r => r.Bowler.DateOfBirth is { } born && AgeOn(born, r.Tournament.EndDate) < AdultAge)
		.ToList();

	var toMark = minors.Where(r => !r.IsScholarship).ToList();

	new
	{
		PrizeResultsChecked = results.Count,
		UnderAge = minors.Count,
		AlreadyMarked = minors.Count - toMark.Count,
		ToMark = toMark.Count,
		Bowlers = toMark.Select(r => r.BowlerId).Distinct().Count(),
		Amount = toMark.Sum(r => r.PrizeMoney)
	}.Dump("Summary");

	toMark.Select(Describe).ToList().Dump($"To be marked as scholarship ({toMark.Count})");

	// Not marked, but worth a look: the website would allow these (under 18 on January 1).
	var turned18 = results
		.Where(r => r.Bowler.DateOfBirth is { } born
			&& AgeOn(born, r.Tournament.EndDate) >= AdultAge
			&& born.AddYears(AdultAge) > new DateOnly(r.Tournament.EndDate.Year, 1, 1))
		.Select(Describe)
		.ToList();

	turned18.Dump($"NOT marked: under {AdultAge} on January 1, but {AdultAge} by the tournament ({turned18.Count})");

	// Age unknown, so never marked. Fix the birth date and run again if any of these are minors.
	var noBirthDate = results
		.Where(r => r.Bowler.DateOfBirth is null)
		.Select(Describe)
		.ToList();

	noBirthDate.Dump($"NOT marked: no date of birth ({noBirthDate.Count})");

	// The same results, one row per bowler: the list of birth dates to collect.
	var missingBirthDates = results
		.Where(r => r.Bowler.DateOfBirth is null)
		.GroupBy(r => r.Bowler)
		.Select(g => new
		{
			BowlerId = g.Key.DomainId,
			g.Key.LegacyId,
			Bowler = FullName(g.Key),
			PrizeResults = g.Count(),
			Amount = g.Sum(r => r.PrizeMoney)
		})
		.OrderByDescending(b => b.Amount)
		.ThenBy(b => b.Bowler)
		.ToList();

	missingBirthDates.Dump($"Bowlers missing a date of birth ({missingBirthDates.Count})");

	if (!Commit)
	{
		$"Dry run - {toMark.Count} results would be marked. Set Commit = true to write.".Dump("Write");
		return;
	}

	foreach (var result in toMark)
		result.IsScholarship = true;

	SaveChanges();

	new { Marked = toMark.Count }.Dump("Write");
}

object Describe(App_TournamentResults r) => new
{
	Bowler = FullName(r.Bowler),
	Tournament = r.Tournament.Name,
	Date = r.Tournament.EndDate,
	Amount = r.PrizeMoney,
	Age = r.Bowler.DateOfBirth is { } born ? AgeOn(born, r.Tournament.EndDate) : (int?)null,
	r.Bowler.DateOfBirth
};

static string FullName(Bowlers b)
	=> string.Join(" ", new[] { b.FirstName, b.MiddleName, b.LastName, b.Suffix }
		.Where(part => !string.IsNullOrWhiteSpace(part)));

/// <summary>Whole years completed on the given date.</summary>
static int AgeOn(DateOnly born, DateOnly date)
{
	var age = date.Year - born.Year;
	return born.AddYears(age) > date ? age - 1 : age;
}
