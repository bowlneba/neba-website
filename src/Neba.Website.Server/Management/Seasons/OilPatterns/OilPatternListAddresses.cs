namespace Neba.Website.Server.Management.Seasons.OilPatterns;

/// <summary>
/// The addresses the list has asked for and not yet seen. An address that a later request has already replaced
/// must not overwrite what the person has typed or moved since.
/// </summary>
internal sealed class OilPatternListAddresses
{
    private readonly List<OilPatternListQuery> _sent = [];

    public void Send(OilPatternListQuery query) => _sent.Add(query);

    /// <summary>
    /// True when the page should take <paramref name="query"/> as its state: it is the last one asked for,
    /// or one the page never asked for, such as Back.
    /// </summary>
    public bool Arrive(OilPatternListQuery query)
    {
        var index = _sent.IndexOf(query);

        if (index < 0)
        {
            _sent.Clear();
            return true;
        }

        _sent.RemoveRange(0, index + 1);
        return _sent.Count == 0;
    }
}
