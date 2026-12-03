using Neba.Api.BackgroundJobs;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.BackgroundJobs;

[UnitTest]
[Component("BackgroundJobs")]
public sealed class JobAttemptTests
{
    private static readonly HangfireSettings Settings = new()
    {
        WorkerCount = 1,
        SucceededJobsRetentionDays = 1,
        DeletedJobsRetentionDays = 1,
        FailedJobsRetentionDays = 1,
        AutomaticRetryAttempts = 3
    };

    [Theory(DisplayName = "Only the run after the last retry should be final")]
    [InlineData(null, false, TestDisplayName = "First run")]
    [InlineData("2", false, TestDisplayName = "One retry left")]
    [InlineData("3", true, TestDisplayName = "Last retry")]
    public void IsFinal_ShouldReadTheRetryCount(string? retryCount, bool final)
    {
        // Arrange
        using var scope = new TestPerformContextScope();

        if (retryCount is not null)
        {
            scope.Context.Connection.SetJobParameter(scope.Context.BackgroundJob.Id, "RetryCount", retryCount);
        }

        AmbientJobConsole.Set(scope.Context);

        try
        {
            // Act
            var result = new HangfireJobAttempt(Settings).IsFinal;

            // Assert
            result.ShouldBe(final);
        }
        finally
        {
            AmbientJobConsole.Clear();
        }
    }

    [Fact(DisplayName = "Nothing should be final outside a job")]
    public void IsFinal_ShouldBeFalse_OutsideAJob()
    {
        // Arrange
        var sut = new HangfireJobAttempt(Settings);

        // Act
        var result = sut.IsFinal;

        // Assert
        result.ShouldBeFalse();
    }
}
