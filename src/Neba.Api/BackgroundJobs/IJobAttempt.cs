namespace Neba.Api.BackgroundJobs;

/// <summary>Tells a running job whether Hangfire will retry it if it fails.</summary>
internal interface IJobAttempt
{
    /// <summary>True when a failure now is final. False outside a job.</summary>
    bool IsFinal { get; }
}
