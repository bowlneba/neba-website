using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.RefreshPendingTinChecks;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting.RefreshPendingTinChecks;

[UnitTest]
[Component("TaxReporting")]
public sealed class TinFollowUpsTests
{
    [Fact(DisplayName = "ScheduleFollowUps should schedule the status job at 1, 5, 15, 30 and 60 minutes")]
    public void ScheduleFollowUps_ShouldScheduleLooksForAnHour()
    {
        // Arrange
        List<TimeSpan> delays = [];
        var scheduler = new Mock<IBackgroundJobScheduler>(MockBehavior.Strict);
        scheduler
            .Setup(s => s.Schedule(It.IsAny<RefreshPendingTinChecksJob>(), It.IsAny<TimeSpan>()))
            .Callback((RefreshPendingTinChecksJob _, TimeSpan delay) => delays.Add(delay))
            .Returns("job-id");

        // Act
        scheduler.Object.ScheduleFollowUps();

        // Assert
        delays.ShouldBe([
            TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(15),
            TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60)
        ]);
    }
}
