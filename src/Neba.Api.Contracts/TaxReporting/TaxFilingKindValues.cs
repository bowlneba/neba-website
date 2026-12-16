namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The kinds of staff filing action.</summary>
public static class TaxFilingKindValues
{
    /// <summary>Create drafts.</summary>
    public const string Prepare = "prepare";

    /// <summary>Send drafts.</summary>
    public const string File = "file";

    /// <summary>Delete drafts.</summary>
    public const string Discard = "discard";

    /// <summary>Order a mailed copy.</summary>
    public const string Mail = "mail";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Prepare, File, Discard, Mail];
}
