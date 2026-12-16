namespace Neba.Api.Contracts.TaxReporting;

/// <summary>Tries at TIN checks. The API's tax profile and the website share these.</summary>
public static class TinTries
{
    /// <summary>The tries an SSN gets before a wait.</summary>
    public const int Max = 3;
}