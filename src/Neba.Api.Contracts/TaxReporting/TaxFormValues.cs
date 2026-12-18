namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The tax forms, as the API names them in routes and replies. The website shares these.</summary>
public static class TaxFormValues
{
    /// <summary>1099-MISC.</summary>
    public const string Misc1099 = "1099-misc";

    /// <summary>1099-NEC.</summary>
    public const string Nec1099 = "1099-nec";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Misc1099, Nec1099];
}