namespace Neba.Api.Contracts.TaxReporting;

/// <summary>How seriously a readiness check counts, as the API sends it.</summary>
public static class ReadinessSeverityValues
{
    /// <summary>The check stops the year from being ready to file.</summary>
    public const string Blocking = "blocking";

    /// <summary>The check needs a look but leaves the year ready.</summary>
    public const string Warning = "warning";
}
