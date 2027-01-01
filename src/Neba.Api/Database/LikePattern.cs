namespace Neba.Api.Database;

/// <summary>Builds patterns for <c>EF.Functions.ILike</c>. Always pass <see cref="EscapeCharacter"/> with them.</summary>
internal static class LikePattern
{
    // Said out loud in each query so the escaping does not depend on the database's default.
    public const string EscapeCharacter = "\\";

    /// <summary>A pattern matching any value that contains the trimmed text, with LIKE wildcards matching themselves.</summary>
    public static string Contains(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return "%" + Escape(text.Trim()) + "%";
    }

    /// <summary>A pattern matching the text itself in any letter case.</summary>
    public static string Exactly(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return Escape(text);
    }

    private static string Escape(string text)
        => text
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}