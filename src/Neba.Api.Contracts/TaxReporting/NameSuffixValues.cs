namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The name suffixes, as the API sends and takes them. The website shares these.
/// </summary>
public static class NameSuffixValues
{
    /// <summary>Junior.</summary>
    public const string Jr = "Jr.";

    /// <summary>Senior.</summary>
    public const string Sr = "Sr.";

    /// <summary>The second.</summary>
    public const string II = "II";

    /// <summary>The third.</summary>
    public const string III = "III";

    /// <summary>The fourth.</summary>
    public const string IV = "IV";

    /// <summary>The fifth.</summary>
    public const string V = "V";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Jr, Sr, II, III, IV, V];
}
