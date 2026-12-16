namespace Neba.Api.Contracts.TaxReporting;

/// <summary>How a bowler gets their copy.</summary>
public static class DeliveryMethodValues
{
    /// <summary>By email.</summary>
    public const string OnlineAccess = "onlineAccess";

    /// <summary>By email and mail.</summary>
    public const string PostalAndOnline = "postalAndOnline";

    /// <summary>By mail.</summary>
    public const string PostalOnly = "postalOnly";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [OnlineAccess, PostalAndOnline, PostalOnly];
}
