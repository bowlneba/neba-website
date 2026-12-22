namespace Neba.Api.Tests.Kegel;

internal static class KegelPages
{
    public const string PatternName = "Dead Man's Curve V2";

    // The title as Kegel serves it.
    public const string Pattern = "<html><head><title>Dead Man&#x27;s Curve V2 | Kegel Pattern Library</title></head></html>";

    public static string Titled(string title) => $"<html><head><title>{title}</title></head></html>";
}
