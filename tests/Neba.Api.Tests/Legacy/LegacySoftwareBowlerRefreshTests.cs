using Hangfire;
using Hangfire.Common;
using Hangfire.States;

using Neba.Api.Legacy;
using Neba.Api.Legacy.Bowlers;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Legacy;

[UnitTest]
[Component("Legacy")]
public sealed class LegacySoftwareBowlerRefreshTests
{
    [Fact(DisplayName = "Queue should enqueue the one-bowler sync")]
    public void Queue_ShouldEnqueueUpdateBowlerSync()
    {
        // Arrange
        Job? queued = null;
        var jobs = new Mock<IBackgroundJobClient>(MockBehavior.Strict);
        jobs.Setup(client => client.Create(It.IsAny<Job>(), It.IsAny<EnqueuedState>()))
            .Callback((Job job, IState _) => queued = job)
            .Returns("job-id");

        // Act
        new LegacySoftwareBowlerRefresh(jobs.Object).Queue(42);

        // Assert
        var job = queued.ShouldNotBeNull();
        job.Type.ShouldBe(typeof(UpdateBowlerSyncJob));
        job.Method.Name.ShouldBe(nameof(UpdateBowlerSyncJob.SyncAsync));
        job.Args[0].ShouldBe(42);
    }
}
