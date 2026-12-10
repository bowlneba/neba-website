namespace Neba.Api.Contracts.TaxReporting;

/// <summary>
/// The names of the reasons a bowler with earnings is left out of 1099 filing, as the API sends them.
/// The API's LeftOutReason and the website share these.
/// </summary>
public static class LeftOutReasonValues
{
    /// <summary>The bowler is deceased.</summary>
    public const string Deceased = "deceased";

    /// <summary>The bowler's address is outside the United States.</summary>
    public const string OutsideUnitedStates = "outsideUnitedStates";
}
