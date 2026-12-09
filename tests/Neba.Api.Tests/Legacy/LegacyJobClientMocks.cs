using Hangfire;
using Hangfire.Common;
using Hangfire.States;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Neba.Api.Tests.Legacy;

internal static class LegacyJobClientMocks
{
    /// <summary>A strict client that accepts every job, records it, and runs <paramref name="onQueue"/> at queue time.</summary>
    public static Mock<IBackgroundJobClient> Accepting(List<Job>? queued = null, Action<Job>? onQueue = null)
    {
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs
            .Setup(j => j.Create(It.IsAny<Job>(), It.IsAny<IState>()))
            .Callback<Job, IState>((job, _) =>
            {
                onQueue?.Invoke(job);
                queued?.Add(job);
            })
            .Returns("job-1");

        return jobs;
    }
}

internal sealed class ThrowingSaveInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        => throw new DbUpdateException("Save refused (test).");
}
