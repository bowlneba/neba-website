namespace Neba.Api.Contracts.TaxReporting;

/// <summary>The states of a filing action.</summary>
public static class TaxFilingStateValues
{
    /// <summary>Waiting to run.</summary>
    public const string Queued = "queued";

    /// <summary>Running.</summary>
    public const string Running = "running";

    /// <summary>Finished. Single returns may still have errors.</summary>
    public const string Completed = "completed";

    /// <summary>Stopped before it finished.</summary>
    public const string Failed = "failed";

    /// <summary>Every value.</summary>
    public static IReadOnlyCollection<string> All { get; } = [Queued, Running, Completed, Failed];
}
