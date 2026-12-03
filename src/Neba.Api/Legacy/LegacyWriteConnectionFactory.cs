using System.Data.Common;

using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace Neba.Api.Legacy;

// The only way to a connection that can write to the Software's database. Only SendBowlerAddressToSoftware may take it
// (architecture test). Not an IDbConnection registration, which is what the read jobs take.
internal sealed class LegacyWriteConnectionFactory(IOptions<LegacySettings> settings)
{
    public DbConnection Create()
        => new SqlConnection(BuildConnectionString(settings.Value));

    // The server and database always come from the read connection string.
    internal static string BuildConnectionString(LegacySettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        if (!settings.CanWrite)
        {
            throw new InvalidOperationException("The Software write connection is not configured.");
        }

        var builder = new SqlConnectionStringBuilder(settings.ConnectionString);

        // So the write login is the one used.
        builder.Remove("Integrated Security");
        builder.Remove("Authentication");
        builder.UserID = settings.WriteUsername;
        builder.Password = settings.WritePassword;

        return builder.ConnectionString;
    }

    // The read login without any "@server" suffix; empty when the connection string names none.
    internal static string ReadUsername(string connectionString)
        => string.IsNullOrWhiteSpace(connectionString)
            ? string.Empty
            : LoginName(new SqlConnectionStringBuilder(connectionString).UserID);

    internal static string LoginName(string username)
        => username.Trim().Split('@')[0];
}
