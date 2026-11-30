namespace Neba.Api.Contracts.Series;

/// <summary>Field names a Series error carries, which a client matches on.</summary>
public static class SeriesFieldNames
{
    /// <summary>Placement match play could not be read. The Series did not change, so the page is not stale.</summary>
    public const string PlacementPlay = "Series.PlacementPlay";

    /// <summary>The Series was busy. It did not change, so the page is not stale and the same request can be sent again.</summary>
    public const string AdvancementBusy = "Series.AdvancementBusy";

    /// <summary>The save would reset an Official point list. Resend it with the reset confirmed.</summary>
    public const string PointsListConfirmation = "Series.PointsListConfirmation";
}