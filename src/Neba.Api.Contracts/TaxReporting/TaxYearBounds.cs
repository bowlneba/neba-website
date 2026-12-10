namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The tax years the API accepts. The API's TaxYear and the website share these.</summary>
public static class TaxYearBounds
{
    /// <summary>The earliest tax year.</summary>
    public const int MinYear = 2000;

    /// <summary>The latest tax year.</summary>
    public const int MaxYear = 2100;
}