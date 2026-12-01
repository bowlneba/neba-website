namespace Neba.Website.Server.Management;

/// <summary>
/// One line on Home: how many, of what, and where to do it. It never carries a name or an amount.
/// </summary>
/// <param name="Count">How many are waiting. Home hides a line whose count is zero.</param>
/// <param name="Singular">The text for one, after the count: "address needs verification".</param>
/// <param name="Plural">The text for the rest. Both are written out because the verb changes with the noun, which
/// Humanizer does not do.</param>
/// <param name="Href">The list that shows these items, already filtered.</param>
public sealed record WaitingWork(int Count, string Singular, string Plural, string Href)
{
    /// <summary>The text that goes with the count.</summary>
    public string Text => Count == 1 ? Singular : Plural;
}