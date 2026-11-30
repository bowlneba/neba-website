namespace Neba.Api.Compliance;

/// <summary>Masks a personal value before it is written to an audit store.</summary>
internal static class AuditMask
{
    private const string NonText = "***";

    /// <summary>Safe to apply twice: an audit event is scrubbed on every write.</summary>
    public static object? Apply(object? value)
        => value switch
        {
            null => null,
            string { Length: 0 } => string.Empty,
            string { Length: 1 } => "*",
            string text => $"{text[0]}{new string('*', text.Length - 1)}",
            _ => NonText
        };
}
