namespace Neba.Api.Contracts.BowlingCenters;

/// <summary>Limits on a bowling center's lanes, shared by the API and the website.</summary>
public static class LaneLimits
{
    /// <summary>The highest lane number.</summary>
    public const int MaxLaneNumber = 200;

    /// <summary>The most lane ranges a center can have.</summary>
    public const int MaxRanges = 50;
}