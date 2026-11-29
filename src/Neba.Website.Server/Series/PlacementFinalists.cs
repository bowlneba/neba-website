namespace Neba.Website.Server.Series;

/// <summary>Where the finalist positions of a Placement Round stand.</summary>
public enum PlacementFinalists
{
    /// <summary>The Series has no finalists.</summary>
    None,

    /// <summary>Finalist positions change when the Finale is recorded.</summary>
    Provisional,

    /// <summary>The Finale is Official.</summary>
    Final,
}