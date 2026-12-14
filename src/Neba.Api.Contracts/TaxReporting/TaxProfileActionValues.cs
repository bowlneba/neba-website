namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The names of the actions staff take on a bowler's tax profile.
/// </summary>
public static class TaxProfileActionValues
{
    /// <summary>The name and SSN were marked as verified.</summary>
    public const string ManuallyVerified = "manuallyVerified";

    /// <summary>The legal name was changed.</summary>
    public const string LegalNameChanged = "legalNameChanged";

    /// <summary>The bowler was returned to the software.</summary>
    public const string ReturnedToSoftware = "returnedToSoftware";

    /// <summary>Only the nickname was changed.</summary>
    public const string NicknameChanged = "nicknameChanged";
}