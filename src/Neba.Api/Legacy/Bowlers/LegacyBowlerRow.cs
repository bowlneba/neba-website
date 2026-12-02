namespace Neba.Api.Legacy.Bowlers;

/// <summary>A row of the Software's Bowlers table. Select it with <see cref="SelectColumns"/> only.</summary>
internal sealed record LegacyBowlerRow(
    int Id,
    string FirstName,
    string? MiddleInitial,
    string LastName,
    string? Suffix,
    int Gender,
    DateTime? DateOfBirth,
    string? UsbcId,
    string? Street,
    string? City,
    string? State,
    string? Zip,
    string? Email,
    bool Deceased)
{
    /// <summary>
    /// The column list for every query that reads this row. Dapper matches the constructor by name and position,
    /// so the order here must match the record's parameters.
    /// </summary>
    internal const string SelectColumns = """
        Id,
        FirstName,
        MiddleInitial,
        LastName,
        Suffix,
        Gender,
        DateOfBirth,
        UsbcId,
        MailingAddress_Street AS Street,
        MailingAddress_City AS City,
        MailingAddress_State AS State,
        MailingAddress_Zip AS Zip,
        Email,
        Deceased
        """;
}
