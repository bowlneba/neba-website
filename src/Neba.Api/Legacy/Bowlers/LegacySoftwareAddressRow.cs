namespace Neba.Api.Legacy.Bowlers;

// A Software bowler's address as read through the write login. Dapper matches the constructor by name and position.
internal sealed record LegacySoftwareAddressRow(
    string Street,
    string City,
    string State,
    string Zip,
    decimal? Latitude,
    decimal? Longitude,
    bool Verified,
    bool Deceased)
{
    internal const string SelectColumns = """
        MailingAddress_Street AS Street,
        MailingAddress_City AS City,
        MailingAddress_State AS State,
        MailingAddress_Zip AS Zip,
        MailingAddress_Latitude AS Latitude,
        MailingAddress_Longitude AS Longitude,
        MailingAddress_Verified AS Verified,
        Deceased
        """;

    public string Text
        => LegacyContactMapping.Normalize(Street, City, State, Zip);

    public bool IsBlank
        => LegacyContactMapping.IsBlank(Street, City, Zip);
}
