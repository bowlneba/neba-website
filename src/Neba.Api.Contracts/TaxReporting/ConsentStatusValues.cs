namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Whether a bowler has agreed to get their copy online.</summary>
public static class ConsentStatusValues
{
    /// <summary>No answer. A refusal looks the same.</summary>
    public const string NotYetConsented = "notYetConsented";

    /// <summary>Agreed.</summary>
    public const string Consented = "consented";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [NotYetConsented, Consented];
}
