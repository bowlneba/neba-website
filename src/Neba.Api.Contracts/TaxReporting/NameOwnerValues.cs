namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// Who owns a bowler's legal name and SSN.
/// </summary>
public static class NameOwnerValues
{
    /// <summary>The organization management software owns them.</summary>
    public const string Software = "Software";

    /// <summary>The website owns them.</summary>
    public const string Website = "Website";

    /// <summary>The website owns the legal name; the SSN still comes from the software. Set by a name edit before verification.</summary>
    public const string WebsiteName = "WebsiteName";
}