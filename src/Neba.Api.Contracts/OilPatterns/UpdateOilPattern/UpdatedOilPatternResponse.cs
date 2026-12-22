namespace Neba.Api.Contracts.OilPatterns.UpdateOilPattern;

/// <summary>The result of updating an oil pattern.</summary>
public sealed record UpdatedOilPatternResponse
{
    /// <summary>Warnings from the Kegel check. Empty when there are none.</summary>
    public required IReadOnlyCollection<OilPatternKegelWarningResponse> Warnings { get; init; }
}
