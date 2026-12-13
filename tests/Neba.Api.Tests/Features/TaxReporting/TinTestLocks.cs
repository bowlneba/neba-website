using Neba.Api.BackgroundJobs;

namespace Neba.Api.Tests.Features.TaxReporting;

internal static class TinTestLocks
{
    public static Mock<IKeyedLockProvider> Granting()
    {
        var locks = new Mock<IKeyedLockProvider>(MockBehavior.Strict);
        locks.Setup(l => l.TryAcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Handle());

        return locks;
    }

    private sealed class Handle : IDisposable
    {
        public void Dispose()
        {
            // Nothing is held.
        }
    }
}
