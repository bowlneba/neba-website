namespace Neba.Website.Server.Management.Seasons.OilPatterns;

/// <summary>The list's query parameters, as the address spells them.</summary>
internal sealed record OilPatternListAddress
{
    public string? Search { get; init; }
    public string? MinLength { get; init; }
    public string? MaxLength { get; init; }
    public string? MinRatio { get; init; }
    public string? MaxRatio { get; init; }
    public string? MinVolume { get; init; }
    public string? MaxVolume { get; init; }
    public string? Sort { get; init; }
    public string? Desc { get; init; }
    public string? Page { get; init; }
}
