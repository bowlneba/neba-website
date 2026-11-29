namespace Neba.Api.Features.Series.Domain;

/// <summary>Whether a recompute resets an Official point list.</summary>
public enum PointsListReset
{
    /// <summary>The point list stays as it is.</summary>
    NotAffected,

    /// <summary>The Official point list resets too.</summary>
    Included,
}