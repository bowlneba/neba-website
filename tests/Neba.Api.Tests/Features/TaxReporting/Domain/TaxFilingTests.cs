using Neba.Api.Features.TaxReporting.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.Domain;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxFilingTests
{
    private static readonly DateTimeOffset At = TaxFilingFactory.ValidAt;

    [Fact(DisplayName = "A filing should need at least one return")]
    public void Create_ShouldRefuseNoReturns()
    {
        // Arrange
        var actor = FilingActorFactory.Create();

        // Act
        var result = TaxFiling.Create(
            TaxFilingKind.File, TaxForm.Misc1099, TaxFilingFactory.ValidTaxYear, actor, 0, 0m, At);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.NoReturns);
    }

    [Fact(DisplayName = "A new filing should be queued and keep who asked and their proof")]
    public void Create_ShouldKeepTheActor()
    {
        // Arrange
        var actor = FilingActorFactory.Create();

        // Act
        var filing = TaxFilingFactory.Create(actor: actor);

        // Assert
        filing.State.ShouldBe(TaxFilingState.Queued);
        filing.RequestedBy.ShouldBe(actor.Id);
        filing.RequestedByName.ShouldBe(actor.Name);
        filing.TwoFactorAcceptedAtUtc.ShouldBe(FilingActorFactory.ValidAcceptedAt);
        filing.RequestedAtUtc.ShouldBe(At);
        actor.ToString().ShouldBe(actor.Id);
    }

    [Fact(DisplayName = "Start should save when the work began")]
    public void Start_ShouldRecordStartTime()
    {
        // Arrange
        var filing = TaxFilingFactory.Create();

        // Act
        var result = filing.Start(At.AddMinutes(1));

        // Assert
        result.IsError.ShouldBeFalse();
        filing.State.ShouldBe(TaxFilingState.Running);
        filing.StartedAtUtc.ShouldBe(At.AddMinutes(1));
    }

    [Fact(DisplayName = "A failed filing should keep why and when")]
    public void Fail_ShouldKeepTheReason()
    {
        // Arrange
        var filing = TaxFilingFactory.CreateRunning();

        // Act
        filing.Fail(TaxFilingFailure.NoCredit, At);

        // Assert
        filing.State.ShouldBe(TaxFilingState.Failed);
        filing.FailureCode.ShouldBe(TaxFilingFailure.NoCredit);
        filing.CompletedAtUtc.ShouldBe(At);
    }

    [Fact(DisplayName = "A finished filing should not finish again")]
    public void Finish_ShouldRefuseSecondFinish()
    {
        // Arrange
        var filing = TaxFilingFactory.CreateCompleted();

        // Act
        var result = filing.Fail(TaxFilingFailure.TimedOut, At);

        // Assert
        result.FirstError.ShouldBe(TaxFilingErrors.AlreadyFinished);
        filing.State.ShouldBe(TaxFilingState.Completed);
    }

    [Theory(DisplayName = "A filing should be stuck 30 minutes after it started, or was requested")]
    [InlineData(false, 30, false, TestDisplayName = "Queued, at 30 minutes")]
    [InlineData(false, 31, true, TestDisplayName = "Queued, past 30 minutes")]
    [InlineData(true, 40, false, TestDisplayName = "Running, 30 minutes after it started")]
    [InlineData(true, 41, true, TestDisplayName = "Running, past 30 minutes after it started")]
    public void IsStuck_ShouldUseStartTime(bool started, int minutes, bool expected)
    {
        // Arrange
        var filing = TaxFilingFactory.Create();

        if (started)
        {
            filing.Start(At.AddMinutes(10));
        }

        // Act
        var stuck = filing.IsStuck(At.AddMinutes(minutes));

        // Assert
        stuck.ShouldBe(expected);
    }
}
