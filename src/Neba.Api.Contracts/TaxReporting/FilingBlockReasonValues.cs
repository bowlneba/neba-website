namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Why a bowler's return cannot be prepared.</summary>
public static class FilingBlockReasonValues
{
    /// <summary>No SSN is on file.</summary>
    public const string NoSsn = "noSsn";

    /// <summary>The name and SSN are not verified.</summary>
    public const string TinNotVerified = "tinNotVerified";

    /// <summary>No mailing address.</summary>
    public const string NoAddress = "noAddress";

    /// <summary>A first or last name is too long.</summary>
    public const string NameTooLong = "nameTooLong";

    /// <summary>The name holds characters TaxBandits does not take.</summary>
    public const string NameNotSendable = "nameNotSendable";

    /// <summary>The street or city is too long.</summary>
    public const string AddressTooLong = "addressTooLong";

    /// <summary>Another bowler record holds the same SSN.</summary>
    public const string SharedSsn = "sharedSsn";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } =
        [NoSsn, TinNotVerified, NoAddress, NameTooLong, NameNotSendable, AddressTooLong, SharedSsn];
}
