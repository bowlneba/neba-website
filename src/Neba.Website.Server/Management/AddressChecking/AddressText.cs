using Neba.Website.Server.Contact;

namespace Neba.Website.Server.Management.AddressChecking;

internal static class AddressText
{
    public const string None = "None on file";

    public static string PostalCode(string? postalCode)
        => string.IsNullOrWhiteSpace(postalCode) ? string.Empty : PostalCodeFormatter.FormatForDisplay(postalCode);

    public static string StreetLine(string? street, string? unit)
        => string.Join(' ', Present(street, unit));

    public static string Locality(string? city, string? region, string? postalCode)
        => string.Join(", ", Present(city, string.Join(' ', Present(region, PostalCode(postalCode)))));

    public static string OneLine(string? street, string? unit, string? city, string? region, string? postalCode)
        => string.IsNullOrWhiteSpace(street)
            ? None
            : string.Join(", ", Present(StreetLine(street, unit), Locality(city, region, postalCode)));

    private static IEnumerable<string> Present(params string?[] parts)
        => parts.Where(part => !string.IsNullOrWhiteSpace(part))!;
}
