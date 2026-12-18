using Neba.Api.BackgroundJobs;

namespace Neba.Api.Tests.Features.TaxReporting;

/// <summary>Records what was asked for. Runs nothing.</summary>
internal sealed class RecordingBackgroundJobScheduler : IBackgroundJobScheduler
{
    public List<IBackgroundJob> Enqueued { get; } = [];
    public List<(IBackgroundJob Job, TimeSpan Delay)> Scheduled { get; } = [];
    public List<(string Id, string Cron)> Recurring { get; } = [];
    public List<string> Removed { get; } = [];

    public string Enqueue<TJob>(TJob job) where TJob : IBackgroundJob
    {
        Enqueued.Add(job);

        return "job";
    }

    public List<(IBackgroundJob Job, string Key, TimeSpan Window)> EnqueuedOnce { get; } = [];

    public void EnqueueOnce<TJob>(TJob job, string deduplicationKey, TimeSpan window) where TJob : IBackgroundJob
        => EnqueuedOnce.Add((job, deduplicationKey, window));

    public string Schedule<TJob>(TJob job, TimeSpan delay) where TJob : IBackgroundJob
    {
        Scheduled.Add((job, delay));

        return "job";
    }

    public string Schedule<TJob>(TJob job, DateTimeOffset enqueueAt) where TJob : IBackgroundJob
        => throw new NotSupportedException();

    public void AddOrUpdateRecurring<TJob>(string recurringJobId, TJob job, string cronExpression) where TJob : IBackgroundJob
        => Recurring.Add((recurringJobId, cronExpression));

    public void RemoveRecurring(string recurringJobId) => Removed.Add(recurringJobId);

    public string ContinueJobWith<TJob>(string parentJobId, TJob job) where TJob : IBackgroundJob
        => throw new NotSupportedException();

    public bool Delete(string jobId) => throw new NotSupportedException();
}