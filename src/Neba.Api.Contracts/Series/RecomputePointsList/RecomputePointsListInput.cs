namespace Neba.Api.Contracts.Series.RecomputePointsList;

/// <summary>Recompute point list input.</summary>
public sealed record RecomputePointsListInput
{
    /// <summary>The Version from the last GET.</summary>
    /// <example>3</example>
    public required int Version { get; init; }

    /// <summary>True to reset an Official point list or tournaments to Computed.</summary>
    /// <example>false</example>
    public bool ConfirmResetOfficial { get; init; }
}