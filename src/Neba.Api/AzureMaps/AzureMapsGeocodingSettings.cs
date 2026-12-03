namespace Neba.Api.AzureMaps;

internal sealed class AzureMapsGeocodingSettings
{
    internal const string SectionName = "AzureMaps";

    /// <summary>The Maps account's unique ID. Blank means address lookup is not available.</summary>
    public string AccountId { get; init; } = string.Empty;
}
