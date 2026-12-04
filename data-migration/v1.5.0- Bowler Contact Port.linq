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

using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

// One-time port of each bowler's mailing address, email and deceased mark from the Software (dbo.Bowlers)
// into the website (app.bowlers). Website bowlers are matched by LegacyId.
//
// The rules restate Neba.Api's LegacyContactMapping, LegacyBowlerMapping.ApplyContact and Address.Create
// (docs/plans/bowler-addresses-emails-deceased.md); this script cannot reference Neba.Api.
//
// - Country comes from the state: US state or DC => US, Canadian province or territory => CA, else unreadable.
//   The Software's street holds street and unit together: all of it goes in street, unit null.
// - Blank (street, city and ZIP all blank) and blank email leave the website's value alone.
//   An unreadable address or invalid email is reported; the rest of the bowler still saves.
// - Stand-ins (ZIP 99999 / 999999999): the real address is parsed from the street line. ManualAddresses overrides
//   a parsed or unreadable address. A stand-in with neither gets no address and is reported.
// - Coordinates (this import only) for readable rows: both present, in range and not 0,0. Stand-in and manual
//   addresses get none, since the Software's coordinates do not describe them.
// - legacy_address_text: the normalized Software line, for every readable or stand-in row.
// - A website address (written by the sync since the deploy) with the same normalized text is kept and only gains
//   coordinates if it has none; a different one is replaced.
// - Deceased (in the Software or already on the website): is_deceased = true, email and legacy_address_text cleared,
//   address reduced to region and country. With no address, region-only from the Software state unless a stand-in.
//   date_of_birth is never touched and is_deceased is never set to false.
// - Commit = false is a dry run: every change is computed and dumped, no entity is modified.
//   Single SaveChanges, so a commit is all-or-nothing.
// - AFTER A COMMIT RUN: clear the cache once (account menu, Clear Cache), so the Invitational eligible list drops
//   deceased bowlers at once rather than within its one-day expiry.
//
// The dumps show addresses and emails. Do not commit this script with its output.

/// <summary>
/// Set to true to write to Bowlers. False is a dry run (validate + dump only).
/// </summary>
const bool Commit = false;

async Task Main()
{	
	(Commit ? "COMMIT - changes will be written." : "DRY RUN - nothing will be written.").Dump("Mode");

	var manual = BuildManualAddresses();
	var software = await GetSoftwareBowlersAsync();
	var bowlerMap = BuildBowlerMap();

	var plans = new List<RowPlan>();
	var unknownBowlers = new List<SoftwareBowler>();

	foreach (var row in software)
	{
		if (!bowlerMap.TryGetValue(row.Id, out var bowler))
		{
			unknownBowlers.Add(row);
			continue;
		}

		plans.Add(PlanRow(row, bowler, manual));
	}

	DumpReport(software, plans, unknownBowlers, manual);

	await WriteContactsAsync(plans.Where(p => p.Changed).ToList());
}

#region Settings

/// <summary>
/// #294 takes the Software's coordinates even when MailingAddress_Verified = 0. Set to false to take verified ones only.
/// </summary>
const bool TakeUnverifiedCoordinates = true;

/// <summary>
/// Filled by the product owner before committing. Keyed by legacy id; overrides a stand-in's parsed address or an
/// unreadable address. Region is the two-letter state or province code, which decides the country.
/// These are home addresses: NEVER COMMIT filled-in entries. Remove them before saving to git.
/// </summary>
static readonly Dictionary<int, ManualAddress> ManualAddresses = new()
{
	// [1234] = new(Street: "123 Main St", Unit: null, City: "Toronto", Region: "ON", PostalCode: "M5V 2T6"),
};

record ManualAddress(string Street, string? Unit, string City, string Region, string PostalCode);

#endregion

#region Planning (pure: computes the new values, changes nothing)

/// <summary>
/// Works out what a matched bowler's contact details should become.
/// </summary>
RowPlan PlanRow(SoftwareBowler row, Bowlers bowler, Dictionary<int, PostalAddress> manual)
{
	var before = ReadContact(bowler);
	var read = ReadAddress(row);

	// The mark goes one way. Once deceased (either side), no address or email is taken from the Software.
	if (row.Deceased || before.IsDeceased)
	{
		var regionOnly = before.Address?.ToRegionOnly() ?? ReadRegionOnly(row);
		var marked = new Contact(regionOnly, Coordinates: null, Email: null, IsDeceased: true, LegacyAddressText: null);

		return new RowPlan(row, bowler, before, marked, read, ReadEmail(row),
			Deceased: true, AddressSource: null, CoordinatesTaken: false);
	}

	var after = before;
	var coordinatesTaken = false;

	var (candidate, source) = ResolveAddress(row, read, manual);

	if (candidate is not null)
	{
		var coordinates = read.Kind == AddressKind.Readable && (TakeUnverifiedCoordinates || row.Verified)
			? ReadCoordinates(row)
			: null;

		var sameAddress = before.Address is not null
			&& string.Equals(Normalize(before.Address), Normalize(candidate), StringComparison.Ordinal);

		if (!sameAddress)
		{
			after = after with { Address = candidate, Coordinates = coordinates };
			coordinatesTaken = coordinates is not null;
		}
		else if (before.Coordinates is null && coordinates is not null)
		{
			// Keep the website's address (it may be split into street and unit) and only add coordinates.
			after = after with { Coordinates = coordinates };
			coordinatesTaken = true;
		}
	}

	// The text is always the Software row's, never the parsed or manual address, so the sync sees no change.
	if (read.Kind is AddressKind.Readable or AddressKind.StandIn)
	{
		after = after with { LegacyAddressText = read.Text };
	}

	var email = ReadEmail(row);

	if (email.Kind == EmailKind.Valid && !string.Equals(before.Email, email.Value, StringComparison.OrdinalIgnoreCase))
	{
		after = after with { Email = email.Value };
	}

	return new RowPlan(row, bowler, before, after, read, email,
		Deceased: false, AddressSource: source, CoordinatesTaken: coordinatesTaken);
}

/// <summary>
/// The address to apply for a living bowler, and where it came from. (null, null) leaves the website's alone.
/// </summary>
(PostalAddress? Address, string? Source) ResolveAddress(SoftwareBowler row, AddressRead read, Dictionary<int, PostalAddress> manual)
{
	if (read.Kind == AddressKind.Blank)
	{
		return (null, null);
	}

	if (read.Kind == AddressKind.Readable)
	{
		return (read.Address, "Software");
	}

	if (manual.TryGetValue(row.Id, out var entered))
	{
		return (entered, "Manual");
	}

	return read.Kind == AddressKind.StandIn && ParseStandIn(row.Street).Address is { } parsed
		? (parsed, "Parsed")
		: (null, null);
}

#endregion

#region Software row rules (restated from LegacyContactMapping)

static AddressRead ReadAddress(SoftwareBowler row)
{
	// Blank means street, city and ZIP all blank. A state alone is blank too: the Software leaves only the state
	// on a deceased bowler. Any other gap (a street with no city, say) is unreadable.
	if (string.IsNullOrWhiteSpace(row.Street) && string.IsNullOrWhiteSpace(row.City) && string.IsNullOrWhiteSpace(row.Zip))
	{
		return new AddressRead(AddressKind.Blank, null, null, null);
	}

	var text = Normalize(row.Street, row.City, row.State, row.Zip);

	if (IsStandIn(row.Zip))
	{
		return new AddressRead(AddressKind.StandIn, null, text, null);
	}

	// The Software's Street holds street and unit together, so Unit stays null.
	var (address, problem) = CreateAddress(
		row.Street?.Trim() ?? "", null, row.City?.Trim() ?? "", StateCode(row.State), row.Zip?.Trim() ?? "");

	return address is null
		? new AddressRead(AddressKind.Unreadable, null, text, problem)
		: new AddressRead(AddressKind.Readable, address, text, null);
}

/// <summary>
/// A region-only address from the Software's state, for a deceased bowler with none. Null when the state is not a
/// US state or Canadian province, or the row is a stand-in (its state is the stand-in's, not the bowler's).
/// </summary>
static PostalAddress? ReadRegionOnly(SoftwareBowler row)
{
	var code = StateCode(row.State);

	return code is null || IsStandIn(row.Zip) || CountryOf(code) is not { } country
		? null
		: new PostalAddress("", null, "", code, country, "");
}

static EmailRead ReadEmail(SoftwareBowler row)
{
	if (string.IsNullOrWhiteSpace(row.Email))
	{
		return new EmailRead(EmailKind.Blank, null);
	}

	// Stored as the Software's text, trimmed. Pattern from EmailAddress.Create.
	var email = row.Email.Trim();

	return EmailPattern.IsMatch(email)
		? new EmailRead(EmailKind.Valid, email)
		: new EmailRead(EmailKind.Invalid, null);
}

/// <summary>The one-line form of a website address; street and unit are joined, as the Software stores them.</summary>
static string Normalize(PostalAddress address)
	=> Normalize($"{address.Street} {address.Unit}", address.City, address.Region, address.PostalCode);

// Upper case, single spaces, postal code letters and digits only. Must stay identical to LegacyContactMapping.Normalize,
// or the first sync sees every address as changed.
static string Normalize(string? street, string? city, string? region, string? postalCode)
	=> $"{Clean(street)}, {Clean(city)}, {Clean(region)} {PostalCharacters(postalCode)}".TrimEnd();

static string Clean(string? value)
	=> value is null ? string.Empty : Whitespace.Replace(value, " ").Trim().ToUpperInvariant();

static string PostalCharacters(string? value)
	=> value is null ? string.Empty : string.Concat(value.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();

static string? StateCode(string? state)
	=> string.IsNullOrWhiteSpace(state) ? null : state.Trim().ToUpperInvariant();

static bool IsStandIn(string? zip)
	=> PostalCharacters(zip) is "99999" or "999999999";

static Coordinates? ReadCoordinates(SoftwareBowler row)
{
	if (row.Latitude is not { } latitude || row.Longitude is not { } longitude)
	{
		return null;
	}

	var inRange = latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;

	return !inRange || (latitude == 0 && longitude == 0)
		? null
		: new Coordinates((double)latitude, (double)longitude);
}

#endregion

#region Address validation (restated from Address.Create) and stand-in parsing

static readonly HashSet<string> UsStateCodes =
[
	.. ("AL AK AZ AR CA CO CT DE FL GA HI ID IL IN IA KS KY LA ME MD MA MI MN MS MO MT NE NV NH NJ NM NY NC ND OH OK " +
		"OR PA RI SC SD TN TX UT VT VA WA WV WI WY DC").Split(' ')
];

static readonly HashSet<string> CanadianProvinceCodes = [.. "AB BC MB NB NL NS ON PE QC SK NT NU YT".Split(' ')];

static readonly Regex Whitespace = new(@"\s+");

static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]{2,}$");

static readonly Regex ZipCodePattern = new(@"^\d{5}(-?\d{4})?$");

static readonly Regex CanadianPostalCodePattern = new(
	@"^[ABCEGHJ-NPRSTVXY]\d[ABCEGHJ-NPRSTV-Z] ?\d[ABCEGHJ-NPRSTV-Z]\d$", RegexOptions.IgnoreCase);

// "123 Main St, Toronto, ON M5V 2T6". The comma between street and city is required: without it they cannot be
// told apart. The comma after the city and a trailing country name are optional.
static readonly Regex StandInLinePattern = new(
	@"^(?<street>.+),\s*(?<city>[^,]+?)\s*(?:,\s*|\s+)(?<region>[A-Z]{2})\.?\s*(?:,\s*|\s+)" +
	@"(?<postal>[A-Z]\d[A-Z][ -]?\d[A-Z]\d|\d{5}(?:-?\d{4})?)(?:[,\s]+(?:CANADA|CAN|USA|US))?\.?$",
	RegexOptions.IgnoreCase);

static string? CountryOf(string? regionCode)
	=> regionCode is null ? null
		: UsStateCodes.Contains(regionCode) ? "US"
		: CanadianProvinceCodes.Contains(regionCode) ? "CA"
		: null;

/// <summary>
/// A validated address, or the reason it cannot be read. ZIP is stored as digits only; a Canadian postal code
/// upper case with no space.
/// </summary>
static (PostalAddress? Address, string? Problem) CreateAddress(
	string street, string? unit, string city, string? regionCode, string postalCode)
{
	if (CountryOf(regionCode) is not { } country)
	{
		return (null, "State is not a US state or Canadian province");
	}

	if (string.IsNullOrWhiteSpace(street))
	{
		return (null, "Street is required");
	}

	if (string.IsNullOrWhiteSpace(city))
	{
		return (null, "City is required");
	}

	if (string.IsNullOrWhiteSpace(postalCode))
	{
		return (null, "Postal code is required");
	}

	var pattern = country == "US" ? ZipCodePattern : CanadianPostalCodePattern;

	if (!pattern.IsMatch(postalCode))
	{
		return (null, country == "US" ? "Invalid ZIP code" : "Invalid Canadian postal code");
	}

	var stored = postalCode.Replace(" ", "").Replace("-", "").ToUpperInvariant();

	return (new PostalAddress(street, unit, city, regionCode!, country, stored), null);
}

/// <summary>Reads the real address out of a stand-in's street line.</summary>
static (PostalAddress? Address, string? Problem) ParseStandIn(string? streetLine)
{
	var line = Whitespace.Replace(streetLine ?? "", " ").Trim();
	var match = StandInLinePattern.Match(line);

	if (!match.Success)
	{
		return (null, "Street line is not 'street, city, ST postal'");
	}

	var postal = match.Groups["postal"].Value;

	return IsStandIn(postal)
		? (null, "Street line holds the stand-in ZIP")
		: CreateAddress(
			match.Groups["street"].Value.Trim().TrimEnd(',').Trim(),
			null,
			match.Groups["city"].Value.Trim(),
			match.Groups["region"].Value.ToUpperInvariant(),
			postal);
}

/// <summary>
/// ManualAddresses, validated like any other address and checked against the column lengths. Throws on a bad entry.
/// </summary>
Dictionary<int, PostalAddress> BuildManualAddresses()
{
	var result = new Dictionary<int, PostalAddress>();
	var errors = new List<string>();

	foreach (var (legacyId, entry) in ManualAddresses)
	{
		var unit = string.IsNullOrWhiteSpace(entry.Unit) ? null : entry.Unit.Trim();

		var (address, problem) = CreateAddress(
			entry.Street.Trim(), unit, entry.City.Trim(), StateCode(entry.Region), entry.PostalCode.Trim());

		if (address is null)
		{
			errors.Add($"{legacyId}: {problem}");
		}
		else if (address.Street.Length > 100 || address.Unit?.Length > 50 || address.City.Length > 50)
		{
			errors.Add($"{legacyId}: too long (street 100, unit 50, city 50)");
		}
		else
		{
			result.Add(legacyId, address);
		}
	}

	return errors.Count == 0
		? result
		: throw new InvalidOperationException("Invalid ManualAddresses entries: " + string.Join("; ", errors));
}

#endregion

#region Report

void DumpReport(
	List<SoftwareBowler> software, List<RowPlan> plans, List<SoftwareBowler> unknownBowlers, Dictionary<int, PostalAddress> manual)
{
	var changed = plans.Where(p => p.Changed).ToList();
	var deceased = plans.Where(p => p.Deceased).ToList();
	var alive = plans.Where(p => !p.Deceased).ToList();

	int Alive(AddressKind kind) => alive.Count(p => p.Read.Kind == kind);
	int Emails(EmailKind kind) => alive.Count(p => p.Email.Kind == kind);

	var unreadable = alive.Where(p => p.Read.Kind == AddressKind.Unreadable).ToList();
	var invalidEmails = alive.Where(p => p.Email.Kind == EmailKind.Invalid).ToList();
	var unverified = plans.Where(p => p.CoordinatesTaken && !p.Row.Verified).ToList();
	var deceasedCt = deceased
		.Where(p => StateCode(p.Row.State) == "CT" && string.IsNullOrWhiteSpace(p.Row.Street))
		.ToList();

	var planById = plans.ToDictionary(p => p.Row.Id);

	var standIns = software
		.Where(r => ReadAddress(r).Kind == AddressKind.StandIn)
		.Select(r =>
		{
			var plan = planById.GetValueOrDefault(r.Id);
			var parsed = ParseStandIn(r.Street);

			var outcome = plan is null ? "No website match"
				: plan.Deceased ? "Deceased: no address taken"
				: plan.AddressSource is { } source ? $"{source} address"
				: plan.Before.Address is null ? "NO ADDRESS - add to ManualAddresses"
				: "NOT PARSED - website address left alone; add to ManualAddresses";

			return new
			{
				LegacyId = r.Id,
				Name = $"{r.FirstName} {r.LastName}",
				SoftwareStreet = r.Street,
				SoftwareCity = r.City,
				SoftwareState = r.State,
				SoftwareZip = r.Zip,
				Parsed = parsed.Address?.ToString(),
				ParseProblem = parsed.Problem,
				Manual = manual.GetValueOrDefault(r.Id)?.ToString(),
				WebsiteBefore = plan?.Before.Address?.ToString(),
				WebsiteAfter = plan?.After.Address?.ToString(),
				Outcome = outcome
			};
		})
		.ToList();

	var unusedManual = manual.Keys
		.Where(id => planById.GetValueOrDefault(id) is not { AddressSource: "Manual" })
		.Select(id =>
		{
			var plan = planById.GetValueOrDefault(id);

			return new
			{
				LegacyId = id,
				Reason = plan is null ? "No matched bowler with this legacy id"
					: plan.Deceased ? "Bowler is deceased"
					: $"Software address is {plan.Read.Kind}; only a stand-in or unreadable address is overridden"
			};
		})
		.ToList();

	new
	{
		SoftwareRows = software.Count,
		NoWebsiteMatch = unknownBowlers.Count,
		Matched = plans.Count,
		ToUpdate = changed.Count,
		Unchanged = plans.Count - changed.Count,

		MatchedByAddress = new
		{
			Deceased = deceased.Count,
			LivingBlank = Alive(AddressKind.Blank),
			LivingReadable = Alive(AddressKind.Readable),
			LivingUnreadable = Alive(AddressKind.Unreadable),
			LivingStandIn = Alive(AddressKind.StandIn)
		},

		LivingByEmail = new
		{
			Blank = Emails(EmailKind.Blank),
			Valid = Emails(EmailKind.Valid),
			Invalid = Emails(EmailKind.Invalid)
		},

		Changes = new
		{
			AddressesAdded = alive.Count(p => p.Before.Address is null && p.After.Address is not null),
			AddressesReplaced = alive.Count(p => p.Before.Address is not null && p.Before.Address != p.After.Address),
			CoordinatesTaken = plans.Count(p => p.CoordinatesTaken),
			CoordinatesTakenUnverified = unverified.Count,
			EmailsSet = alive.Count(p => p.Before.Email != p.After.Email),
			LegacyAddressTextSet = alive.Count(p => p.Before.LegacyAddressText != p.After.LegacyAddressText),
			NewlyMarkedDeceased = deceased.Count(p => !p.Before.IsDeceased),
			AlreadyMarkedDeceased = deceased.Count(p => p.Before.IsDeceased),
			DeceasedEndingWithNoRegion = deceased.Count(p => p.After.Address is null)
		},

		StandIns = new
		{
			Total = standIns.Count,
			Parsed = alive.Count(p => p.Read.Kind == AddressKind.StandIn && p.AddressSource == "Parsed"),
			Manual = alive.Count(p => p.Read.Kind == AddressKind.StandIn && p.AddressSource == "Manual"),
			Unresolved = alive.Count(p => p.Read.Kind == AddressKind.StandIn && p.AddressSource is null)
		},

		UnreadableFixedByManual = unreadable.Count(p => p.AddressSource == "Manual"),

		Reconciles =
			software.Count == unknownBowlers.Count + changed.Count + (plans.Count - changed.Count)
			&& software.Count == unknownBowlers.Count + deceased.Count + Alive(AddressKind.Blank)
				+ Alive(AddressKind.Readable) + Alive(AddressKind.Unreadable) + Alive(AddressKind.StandIn)
			&& alive.Count == Emails(EmailKind.Blank) + Emails(EmailKind.Valid) + Emails(EmailKind.Invalid)
	}.Dump("Summary");

	unknownBowlers
		.Select(r => new { LegacyId = r.Id, r.FirstName, r.LastName, r.Deceased })
		.ToList()
		.Dump($"Legacy bowlers with no match in new Bowlers ({unknownBowlers.Count})");

	unreadable
		.Select(p => new
		{
			LegacyId = p.Row.Id,
			Name = p.Name,
			p.Row.Street,
			p.Row.City,
			p.Row.State,
			p.Row.Zip,
			p.Read.Problem,
			WebsiteAfter = p.After.Address?.ToString(),
			FixedByManual = p.AddressSource == "Manual"
		})
		.ToList()
		.Dump($"Unreadable addresses ({unreadable.Count})");

	invalidEmails
		.Select(p => new { LegacyId = p.Row.Id, Name = p.Name, SoftwareEmail = p.Row.Email, WebsiteEmail = p.Before.Email })
		.ToList()
		.Dump($"Invalid emails ({invalidEmails.Count})");

	standIns.Dump($"Stand-in addresses - review every one by hand ({standIns.Count})");

	if (unusedManual.Count > 0)
	{
		unusedManual.Dump($"ManualAddresses entries NOT applied ({unusedManual.Count})");
	}

	unverified
		.Select(p => new
		{
			LegacyId = p.Row.Id,
			Name = p.Name,
			Address = p.After.Address?.ToString(),
			p.After.Coordinates!.Latitude,
			p.After.Coordinates!.Longitude
		})
		.ToList()
		.Dump($"Coordinates taken where MailingAddress_Verified = 0 ({unverified.Count})");

	deceasedCt
		.Select(p => new
		{
			LegacyId = p.Row.Id,
			Name = p.Name,
			p.Row.City,
			p.Row.Zip,
			WebsiteBefore = p.Before.Address?.ToString(),
			WebsiteAfter = p.After.Address?.ToString()
		})
		.ToList()
		.Dump($"Deceased with Software state CT and blank street - could be an erased stand-in ({deceasedCt.Count})");

	changed.Take(25).Select(Describe).ToList().Dump($"Sample updates (25 of {changed.Count})");

	Util.OnDemand($"Show all {changed.Count} planned updates", () => changed.Select(Describe).ToList())
		.Dump("All updates");
}

object Describe(RowPlan p) => new
{
	p.Bowler.Id,
	LegacyId = p.Row.Id,
	Name = p.Name,
	p.Deceased,
	p.AddressSource,
	AddressBefore = p.Before.Address?.ToString(),
	AddressAfter = p.After.Address?.ToString(),
	CoordinatesBefore = p.Before.Coordinates?.ToString(),
	CoordinatesAfter = p.After.Coordinates?.ToString(),
	EmailBefore = p.Before.Email,
	EmailAfter = p.After.Email,
	TextBefore = p.Before.LegacyAddressText,
	TextAfter = p.After.LegacyAddressText
};

#endregion

#region Types

record SoftwareBowler(
	int Id, string FirstName, string LastName,
	string Street, string City, string State, string Zip,
	decimal? Latitude, decimal? Longitude, bool Verified,
	string Email, bool Deceased);

record PostalAddress(string Street, string? Unit, string City, string Region, string Country, string PostalCode)
{
	/// <summary>Only the region and country; for a deceased bowler.</summary>
	public PostalAddress ToRegionOnly() => this with { Street = "", Unit = null, City = "", PostalCode = "" };

	public override string ToString()
		=> string.Join(", ", new[] { Street, Unit, City, $"{Region} {PostalCode}".Trim(), Country }
			.Where(part => !string.IsNullOrEmpty(part)));
}

record Coordinates(double Latitude, double Longitude)
{
	public override string ToString() => FormattableString.Invariant($"{Latitude}, {Longitude}");
}

/// <summary>The website columns this script may write.</summary>
record Contact(PostalAddress? Address, Coordinates? Coordinates, string? Email, bool IsDeceased, string? LegacyAddressText);

enum AddressKind { Blank, StandIn, Readable, Unreadable }

record AddressRead(AddressKind Kind, PostalAddress? Address, string? Text, string? Problem);

enum EmailKind { Blank, Valid, Invalid }

record EmailRead(EmailKind Kind, string? Value);

record RowPlan(
	SoftwareBowler Row, Bowlers Bowler, Contact Before, Contact After, AddressRead Read, EmailRead Email,
	bool Deceased, string? AddressSource, bool CoordinatesTaken)
{
	public bool Changed => Before != After;
	public string Name => $"{Bowler.FirstName} {Bowler.LastName}";
}

#endregion

#region Migration

static Contact ReadContact(Bowlers b)
	=> new(
		b.Country is null
			? null
			: new PostalAddress(b.Street ?? "", b.Unit, b.City ?? "", b.Region ?? "", b.Country, b.PostalCode ?? ""),
		b.Latitude is { } latitude && b.Longitude is { } longitude ? new Coordinates(latitude, longitude) : null,
		b.EmailAddress,
		b.IsDeceased,
		b.LegacyAddressText);

static void ApplyContact(Bowlers b, Contact contact)
{
	b.Street = contact.Address?.Street;
	b.Unit = contact.Address?.Unit;
	b.City = contact.Address?.City;
	b.Region = contact.Address?.Region;
	b.Country = contact.Address?.Country;
	b.PostalCode = contact.Address?.PostalCode;
	b.Latitude = contact.Coordinates?.Latitude;
	b.Longitude = contact.Coordinates?.Longitude;
	b.EmailAddress = contact.Email;
	b.LegacyAddressText = contact.LegacyAddressText;

	// One way only: never set false.
	if (contact.IsDeceased)
	{
		b.IsDeceased = true;
	}
}

/// <summary>
/// Writes the planned values to the already-tracked bowlers. Single SaveChanges, so it is all-or-nothing.
/// </summary>
async Task WriteContactsAsync(List<RowPlan> toUpdate)
{
	if (!Commit)
	{
		$"Dry run - {toUpdate.Count} bowlers would be updated. Set Commit = true to write to Bowlers.".Dump("Write");
		return;
	}

	foreach (var plan in toUpdate)
	{
		ApplyContact(plan.Bowler, plan.After);
	}

	await SaveChangesAsync();

	new { Updated = toUpdate.Count }.Dump("Write");

	Util.Highlight("Now clear the cache once (account menu, Clear Cache), so the Invitational eligible list drops deceased bowlers.")
		.Dump("Next step");
}

/// <summary>
/// Legacy bowler id -> new Bowlers entity (tracked). Throws on duplicate legacy ids.
/// </summary>
Dictionary<int, Bowlers> BuildBowlerMap()
	=> Bowlers
		.Where(b => b.LegacyId != null)
		.AsEnumerable()
		.ToDictionary(b => b.LegacyId!.Value);

/// <summary>
/// Every Software bowler, so the summary reconciles to the table's row count.
/// </summary>
async Task<List<SoftwareBowler>> GetSoftwareBowlersAsync()
{
	var table = await QuerySoftwareDatabaseAsync("""
		select Id, FirstName, LastName,
			MailingAddress_Street, MailingAddress_City, MailingAddress_State, MailingAddress_Zip,
			MailingAddress_Latitude, MailingAddress_Longitude, MailingAddress_Verified,
			Email, Deceased
		from dbo.Bowlers
		order by Id
		""");

	return [.. table.AsEnumerable().Select(r => new SoftwareBowler(
		r.Field<int>("Id"),
		r.Field<string>("FirstName")!,
		r.Field<string>("LastName")!,
		r.Field<string>("MailingAddress_Street")!,
		r.Field<string>("MailingAddress_City")!,
		r.Field<string>("MailingAddress_State")!,
		r.Field<string>("MailingAddress_Zip")!,
		r.Field<decimal?>("MailingAddress_Latitude"),
		r.Field<decimal?>("MailingAddress_Longitude"),
		r.Field<bool>("MailingAddress_Verified"),
		r.Field<string>("Email")!,
		r.Field<bool>("Deceased")))];
}

#endregion

#region Database Queries

public async Task<DataTable> QuerySoftwareDatabaseAsync(string query)
	=> await QueryDatabaseAsync(Util.GetPassword("nebamgmtv3.connectionstring"), query);

private async Task<DataTable> QueryDatabaseAsync(string connectionString, string query)
{
	using SqlConnection connection = new(connectionString);

	await connection.OpenAsync();

	using SqlCommand command = new(query, connection);
	SqlDataAdapter sqlDataAdapter = new(command);

	DataTable dataTable = new();
	await Task.Run(() => sqlDataAdapter.Fill(dataTable));

	return dataTable;
}

#endregion
