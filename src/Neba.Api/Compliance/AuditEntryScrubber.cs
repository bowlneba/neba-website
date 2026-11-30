using Audit.EntityFramework;

namespace Neba.Api.Compliance;

/// <summary>Applies column classifications to every value an EF audit entry carries.</summary>
internal static class AuditEntryScrubber
{
    public const string Redacted = "[redacted]";

    public static void Apply(EventEntry entry, IReadOnlyDictionary<string, AuditSensitivity> columns)
    {
        entry.Entity = null;
        entry.ValidationResults = null;

        Apply(entry.ColumnValues, columns);
        Apply(entry.PrimaryKey, columns);

        foreach (var change in entry.Changes ?? [])
        {
            change.OriginalValue = Value(change.ColumnName, change.OriginalValue, columns);
            change.NewValue = Value(change.ColumnName, change.NewValue, columns);
        }
    }

    private static void Apply(IDictionary<string, object>? values, IReadOnlyDictionary<string, AuditSensitivity> columns)
    {
        if (values is null)
        {
            return;
        }

        foreach (var column in values.Keys.ToList())
        {
            values[column] = Value(column, values[column], columns)!;
        }
    }

    private static object? Value(string column, object? value, IReadOnlyDictionary<string, AuditSensitivity> columns)
    {
        if (!columns.TryGetValue(column, out var sensitivity))
        {
            return Redacted;
        }

        return sensitivity switch
        {
            AuditSensitivity.Public => value,
            AuditSensitivity.Personal => AuditMask.Apply(value),
            _ => Redacted
        };
    }
}