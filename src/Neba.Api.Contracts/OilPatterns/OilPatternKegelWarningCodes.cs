namespace Neba.Api.Contracts.OilPatterns;

/// <summary>Codes of <see cref="OilPatternKegelWarningResponse"/>.</summary>
public static class OilPatternKegelWarningCodes
{
    /// <summary>Kegel could not be reached, so the ID was not checked.</summary>
    public const string NotChecked = "kegelNotChecked";

    /// <summary>Kegel names the pattern differently.</summary>
    public const string NameMismatch = "kegelNameMismatch";
}
