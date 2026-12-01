using Npgsql;

namespace Neba.Api.Auditing;

/// <summary>Describes a failed save without any message text, which can quote stored values.</summary>
internal static class AuditFailureSummary
{
    public const string FieldName = "FailureSummary";

    public static string From(Exception exception)
    {
        var parts = new List<string>();

        for (var current = exception; current is not null; current = current.InnerException)
        {
            parts.Add(current.GetType().Name);

            if (current is PostgresException postgres)
            {
                parts.Add($"SqlState={postgres.SqlState}");

                if (postgres.ConstraintName is not null)
                {
                    parts.Add($"Constraint={postgres.ConstraintName}");
                }
            }
        }

        return string.Join("; ", parts);
    }
}