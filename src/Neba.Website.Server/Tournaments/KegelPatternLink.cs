namespace Neba.Website.Server.Tournaments;

internal static class KegelPatternLink
{
    private const string Host = "patternlibrary.kegel.net";

    public static string For(Guid kegelId) => "https://" + Host + "/pattern/" + kegelId;

    /// <summary>Reads an ID, or a pasted library address.</summary>
    public static bool TryReadId(string text, out Guid kegelId)
    {
        var value = text.Trim();

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Host.Equals(Host, StringComparison.OrdinalIgnoreCase))
        {
            var parts = uri.AbsolutePath.Trim('/').Split('/');
            value = parts is ["pattern", var id] ? id : string.Empty;
        }

        return Guid.TryParse(value, out kegelId) && kegelId != Guid.Empty;
    }
}
