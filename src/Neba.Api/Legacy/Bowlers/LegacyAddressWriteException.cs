using Microsoft.Data.SqlClient;

namespace Neba.Api.Legacy.Bowlers;

/// <summary>
/// Replaces whatever a call to the organization management software threw. Those messages can quote values, and
/// Hangfire, the logs and the job failure alert would keep them, so <see cref="Sanitize"/> adds no inner exception.
/// </summary>
public sealed class LegacyAddressWriteException
    : Exception
{
    /// <summary>Creates the exception.</summary>
    public LegacyAddressWriteException()
    { }

    /// <summary>Creates the exception with a message.</summary>
    public LegacyAddressWriteException(string message)
        : base(message)
    { }

    /// <summary>Creates the exception with a message and a cause.</summary>
    public LegacyAddressWriteException(string message, Exception innerException)
        : base(message, innerException)
    { }

    /// <summary>The SQL Server error number, when the cause was a SQL error.</summary>
    public int? ErrorNumber { get; private init; }

    /// <summary>A replacement that carries only the error number or the type name of <paramref name="exception"/>.</summary>
    public static LegacyAddressWriteException Sanitize(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception is SqlException sql
            ? new LegacyAddressWriteException($"Writing an address to the Software failed (SQL error {sql.Number}).")
            {
                ErrorNumber = sql.Number
            }
            : new LegacyAddressWriteException($"Writing an address to the Software failed ({exception.GetType().Name}).");
    }
}
