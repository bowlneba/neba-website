namespace Neba.Website.Server.Management.BowlingCenters;

/// <summary>Why a lane save did not go through.</summary>
public sealed record LaneNotice(string? Heading, IReadOnlyList<string> Messages, bool OfferReload = false);
