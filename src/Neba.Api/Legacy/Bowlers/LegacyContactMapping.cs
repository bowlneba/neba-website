using System.Text.RegularExpressions;

using ErrorOr;

using Neba.Api.Contacts.Domain;

namespace Neba.Api.Legacy.Bowlers;

internal enum LegacyAddressKind
{
    Blank,
    StandIn,
    Readable,
    Unreadable
}

/// <summary>A Software address as read: the address when readable, and the normalized one-line text unless blank.</summary>
internal sealed record LegacyAddressRead(LegacyAddressKind Kind, Address? Address, string? Text);

internal enum LegacyEmailKind
{
    Blank,
    Valid,
    Invalid
}

internal sealed record LegacyEmailRead(LegacyEmailKind Kind, EmailAddress? EmailAddress);

// Reads a Software row's address and email. Pure: no database, no logging.
internal static partial class LegacyContactMapping
{
    private static readonly LegacyAddressRead BlankAddress = new(LegacyAddressKind.Blank, null, null);
    private static readonly LegacyEmailRead BlankEmail = new(LegacyEmailKind.Blank, null);
    private static readonly LegacyEmailRead InvalidEmail = new(LegacyEmailKind.Invalid, null);

    public static LegacyAddressRead ReadAddress(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (IsBlank(row.Street, row.City, row.Zip))
        {
            return BlankAddress;
        }

        var text = Normalize(row);

        if (IsStandIn(row.Zip))
        {
            return new LegacyAddressRead(LegacyAddressKind.StandIn, null, text);
        }

        // The Software's Street holds street and unit together, so Unit stays null.
        var street = row.Street?.Trim() ?? string.Empty;
        var city = row.City?.Trim() ?? string.Empty;
        var zip = row.Zip?.Trim() ?? string.Empty;
        var code = StateCode(row.State);

        if (code is not null && UsState.TryFromValue(code, out var state))
        {
            return ToRead(Address.Create(street, null, city, state, zip), text);
        }

        if (code is not null && CanadianProvince.TryFromValue(code, out var province))
        {
            return ToRead(Address.Create(street, null, city, province, zip), text);
        }

        // Neither a US state nor a Canadian province: the country cannot be known.
        return new LegacyAddressRead(LegacyAddressKind.Unreadable, null, text);
    }

    /// <summary>
    /// Blank means street, city and ZIP all blank. A state alone is blank too: the Software leaves only the state on a
    /// deceased bowler. Any other gap (a street with no city, say) is unreadable.
    /// </summary>
    public static bool IsBlank(string? street, string? city, string? zip)
        => string.IsNullOrWhiteSpace(street) && string.IsNullOrWhiteSpace(city) && string.IsNullOrWhiteSpace(zip);

    /// <summary>
    /// A region-only address from the Software's state, for a deceased bowler with none. Null when the state is not a
    /// US state or Canadian province, or the row is a stand-in (its state is the stand-in's, not the bowler's).
    /// </summary>
    public static Address? ReadRegionOnly(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        var code = StateCode(row.State);
        return code switch
        {
            null => null,
            _ when IsStandIn(row.Zip) => null,
            _ when UsState.TryFromValue(code, out var state) => Address.CreateRegionOnly(state),
            _ when CanadianProvince.TryFromValue(code, out var province) => Address.CreateRegionOnly(province),
            _ => null
        };
    }

    public static LegacyEmailRead ReadEmail(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (string.IsNullOrWhiteSpace(row.Email))
        {
            return BlankEmail;
        }

        // Stored as the Software's text, trimmed.
        var email = EmailAddress.Create(row.Email.Trim());

        return email.IsError ? InvalidEmail : new LegacyEmailRead(LegacyEmailKind.Valid, email.Value);
    }

    /// <summary>The one-line form of a Software row's address.</summary>
    public static string Normalize(LegacyBowlerRow row)
    {
        ArgumentNullException.ThrowIfNull(row);

        return Normalize(row.Street, row.City, row.State, row.Zip);
    }

    /// <summary>The one-line form of a website address; street and unit are joined, as the Software stores them.</summary>
    public static string Normalize(Address address)
    {
        ArgumentNullException.ThrowIfNull(address);

        return Normalize($"{address.Street} {address.Unit}", address.City, address.Region, address.PostalCode);
    }

    /// <summary>
    /// The one-line form of the Software's four address columns. Upper case, single spaces, postal code letters and
    /// digits only, so case, spacing and ZIP punctuation never read as a change. Each part is cleaned before joining,
    /// so a trailing space cannot shift a separator.
    /// </summary>
    public static string Normalize(string? street, string? city, string? region, string? postalCode)
        => $"{Clean(street)}, {Clean(city)}, {Clean(region)} {PostalCharacters(postalCode)}".TrimEnd();

    private static string Clean(string? value)
        => value is null ? string.Empty : Whitespace().Replace(value, " ").Trim().ToUpperInvariant();

    private static string PostalCharacters(string? value)
        => value is null ? string.Empty : string.Concat(value.Where(char.IsAsciiLetterOrDigit)).ToUpperInvariant();

    private static string? StateCode(string? state)
        => string.IsNullOrWhiteSpace(state) ? null : state.Trim().ToUpperInvariant();

    // The Software marks a bowler outside the US with ZIP 99999 (stored as 99999 or 999999999) and the real address in line 1.
    private static bool IsStandIn(string? zip)
        => PostalCharacters(zip) is "99999" or "999999999";

    private static LegacyAddressRead ToRead(ErrorOr<Address> address, string text)
        => address.IsError
            ? new LegacyAddressRead(LegacyAddressKind.Unreadable, null, text)
            : new LegacyAddressRead(LegacyAddressKind.Readable, address.Value, text);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}