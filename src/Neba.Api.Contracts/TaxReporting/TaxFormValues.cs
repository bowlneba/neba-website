namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The tax forms, as the API names them in routes and replies. The website shares these.</summary>
public static class TaxFormValues
{
    /// <summary>1099-MISC.</summary>
    public const string Misc1099 = "1099-misc";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Misc1099];
}
