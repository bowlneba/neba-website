using System.Diagnostics.CodeAnalysis;

using Microsoft.Data.SqlClient;

using Neba.Api.Legacy.Bowlers;

namespace Neba.TestFactory.Legacy;

// The slice of the Software's Bowlers table the write-back, grants and round-trip tests need: the weekly sync's
// columns plus the coordinates, the verified mark and the SSN.
internal static class LegacySoftwareBowlersTable
{
    public const string SsnColumn = "SSN";

    private const string CreateSql = """
        CREATE TABLE Bowlers (
            Id int PRIMARY KEY,
            FirstName nvarchar(100) NOT NULL,
            MiddleInitial nvarchar(10) NULL,
            LastName nvarchar(100) NOT NULL,
            Suffix nvarchar(10) NULL,
            Gender int NOT NULL,
            DateOfBirth datetime NULL,
            UsbcId nvarchar(20) NULL,
            SSN nvarchar(max) NULL,
            MailingAddress_Street nvarchar(50) NOT NULL DEFAULT '',
            MailingAddress_City nvarchar(50) NOT NULL DEFAULT '',
            MailingAddress_State nvarchar(2) NOT NULL DEFAULT '',
            MailingAddress_Zip nvarchar(9) NOT NULL DEFAULT '',
            MailingAddress_Latitude decimal(7, 5) NULL,
            MailingAddress_Longitude decimal(8, 5) NULL,
            MailingAddress_Verified bit NOT NULL DEFAULT 0,
            Email nvarchar(50) NOT NULL DEFAULT '',
            Deceased bit NOT NULL DEFAULT 0,
            Audit_UpdatedTimestamp datetime NOT NULL
        )
        """;

    private const string SetAddressSql = """
        UPDATE Bowlers SET
            MailingAddress_Street = @Street, MailingAddress_City = @City, MailingAddress_State = @State,
            MailingAddress_Zip = @Zip, MailingAddress_Latitude = @Latitude, MailingAddress_Longitude = @Longitude,
            MailingAddress_Verified = @Verified, Deceased = @Deceased, Audit_UpdatedTimestamp = @UpdatedAt
        WHERE Id = @Id
        """;

    private static readonly DateTime ValidUpdatedAt = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Unspecified);

    // Pass to LegacySqlServerFixture.GetOrCreateDatabaseAsync.
    public static async Task CreateAsync(SqlConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = CreateSql;
        await command.ExecuteNonQueryAsync();
    }

    // Defaults to an unverified row with no coordinates, holding the factory's default address.
    // ssn is the Software's ciphertext (LegacySsnSamples). Null leaves the column empty, as for most bowlers.
    public static async Task InsertAsync(
        SqlConnection connection,
        int id = LegacyBowlerRowFactory.ValidId,
        LegacySoftwareAddressRow? address = null,
        DateTime? updatedAt = null,
        string? ssn = null)
    {
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText = """
                INSERT INTO Bowlers (Id, FirstName, LastName, Gender, SSN, Audit_UpdatedTimestamp)
                VALUES (@Id, @FirstName, @LastName, 0, @Ssn, @UpdatedAt)
                """;
            insert.Parameters.AddWithValue("@Ssn", (object?)ssn ?? DBNull.Value);
            insert.Parameters.AddWithValue("@Id", id);
            insert.Parameters.AddWithValue("@FirstName", LegacyBowlerRowFactory.ValidFirstName);
            insert.Parameters.AddWithValue("@LastName", LegacyBowlerRowFactory.ValidLastName);
            insert.Parameters.AddWithValue("@UpdatedAt", updatedAt ?? ValidUpdatedAt);
            await insert.ExecuteNonQueryAsync();
        }

        await SetAddressAsync(
            connection,
            id,
            address ?? LegacySoftwareAddressRowFactory.Create(verified: false) with { Latitude = null, Longitude = null },
            updatedAt);
    }

    public static async Task SetNameAsync(SqlConnection connection, int id, string firstName, string lastName)
    {
        await using var update = connection.CreateCommand();
        update.CommandText = "UPDATE Bowlers SET FirstName = @FirstName, LastName = @LastName WHERE Id = @Id";
        update.Parameters.AddWithValue("@Id", id);
        update.Parameters.AddWithValue("@FirstName", firstName);
        update.Parameters.AddWithValue("@LastName", lastName);
        await update.ExecuteNonQueryAsync();
    }

    // Stands in for a save in the Software.
    public static async Task SetAddressAsync(
        SqlConnection connection,
        int id,
        LegacySoftwareAddressRow address,
        DateTime? updatedAt = null,
        SqlTransaction? transaction = null)
    {
        await using var update = connection.CreateCommand();
        update.Transaction = transaction;
        update.CommandText = SetAddressSql;
        update.Parameters.AddWithValue("@Id", id);
        update.Parameters.AddWithValue("@Street", address.Street);
        update.Parameters.AddWithValue("@City", address.City);
        update.Parameters.AddWithValue("@State", address.State);
        update.Parameters.AddWithValue("@Zip", address.Zip);
        update.Parameters.AddWithValue("@Latitude", address.Latitude.HasValue ? (object)address.Latitude.Value : DBNull.Value);
        update.Parameters.AddWithValue("@Longitude", address.Longitude.HasValue ? (object)address.Longitude.Value : DBNull.Value);
        update.Parameters.AddWithValue("@Verified", address.Verified);
        update.Parameters.AddWithValue("@Deceased", address.Deceased);
        update.Parameters.AddWithValue("@UpdatedAt", updatedAt ?? ValidUpdatedAt);
        await update.ExecuteNonQueryAsync();
    }

    [SuppressMessage("Security", "CA2100:Review SQL queries for security vulnerabilities", Justification = "Built from a constant column list.")]
    public static async Task<LegacySoftwareAddressRow?> ReadAsync(SqlConnection connection, int id = LegacyBowlerRowFactory.ValidId)
    {
        await using var select = connection.CreateCommand();
        select.CommandText = $"SELECT {LegacySoftwareAddressRow.SelectColumns} FROM Bowlers WHERE Id = @Id";
        select.Parameters.AddWithValue("@Id", id);
        await using var reader = await select.ExecuteReaderAsync();

        return !await reader.ReadAsync()
            ? null
            : new LegacySoftwareAddressRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                await ReadNullableDecimalAsync(reader, 4),
                await ReadNullableDecimalAsync(reader, 5),
                reader.GetBoolean(6),
                reader.GetBoolean(7));
    }

    private static async Task<decimal?> ReadNullableDecimalAsync(SqlDataReader reader, int ordinal)
        => await reader.IsDBNullAsync(ordinal) ? null : reader.GetDecimal(ordinal);
}