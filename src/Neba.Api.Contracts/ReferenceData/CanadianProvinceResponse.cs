namespace Neba.Api.Contracts.ReferenceData;

/// <summary>
/// Represents a single Canadian province or territory as a display name / postal-code pair, for populating province dropdowns.
/// </summary>
public sealed record CanadianProvinceResponse
{
    /// <summary>
    /// The province's full display name (e.g. "Ontario").
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// The province's postal abbreviation (e.g. "ON").
    /// </summary>
    public required string Code { get; init; }
}
