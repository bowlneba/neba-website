using System.Diagnostics.Metrics;

using ErrorOr;

using Neba.Api.Security;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Security;

[UnitTest]
[Component("Security")]
public sealed class SecurityMetricsTests
{
    // ShouldContain (not ShouldHaveSingleItem): other tests call the same static methods while this listener is active.

    [Fact(DisplayName = "RecordResetRequest should add one count tagged with the result")]
    public void RecordResetRequest_ShouldAddCount_WithResultTag()
    {
        // Arrange
        var measurements = new List<(string Instrument, long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = BuildListener(measurements);

        // Act
        SecurityMetrics.RecordResetRequest("cooldown");

        // Assert
        measurements.ShouldContain(m =>
            m.Instrument == SecurityMetrics.ResetRequestCountName &&
            m.Value == 1 &&
            m.Tags.Any(t => t.Key == "result" && (string?)t.Value == "cooldown"));
    }

    [Fact(DisplayName = "RecordPasswordChange should add one count tagged with the result")]
    public void RecordPasswordChange_ShouldAddCount_WithResultTag()
    {
        // Arrange
        var measurements = new List<(string Instrument, long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = BuildListener(measurements);

        // Act
        SecurityMetrics.RecordPasswordChange("locked_out");

        // Assert
        measurements.ShouldContain(m =>
            m.Instrument == SecurityMetrics.PasswordChangeCountName &&
            m.Value == 1 &&
            m.Tags.Any(t => t.Key == "result" && (string?)t.Value == "locked_out"));
    }

    private static MeterListener BuildListener(List<(string Instrument, long Value, KeyValuePair<string, object?>[] Tags)> measurements)
    {
        var listener = new MeterListener
        {
            InstrumentPublished = (instrument, l) =>
            {
                if (instrument.Meter.Name == SecurityMetrics.MeterName)
                {
                    l.EnableMeasurementEvents(instrument);
                }
            }
        };

        listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) =>
        {
            lock (measurements)
            {
                measurements.Add((instrument.Name, value, tags.ToArray()));
            }
        });

        listener.Start();
        return listener;
    }

    [Theory(DisplayName = "RecordTwoFactorSignIn should tag the result and the method")]
    [InlineData(false, "app", TestDisplayName = "App code")]
    [InlineData(true, "recovery_code", TestDisplayName = "Recovery code")]
    public void RecordTwoFactorSignIn_ShouldAddCount_WithResultAndMethodTags(bool isRecoveryCode, string method)
    {
        // Arrange
        var measurements = new List<(string Instrument, long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = BuildListener(measurements);

        // Act
        SecurityMetrics.RecordTwoFactorSignIn("wrong_code", isRecoveryCode);

        // Assert
        measurements.ShouldContain(m =>
            m.Instrument == SecurityMetrics.TwoFactorSignInCountName &&
            m.Value == 1 &&
            m.Tags.Any(t => t.Key == "result" && (string?)t.Value == "wrong_code") &&
            m.Tags.Any(t => t.Key == "method" && (string?)t.Value == method));
    }

    [Fact(DisplayName = "RecordTwoFactorChange should tag the action and the result")]
    public void RecordTwoFactorChange_ShouldAddCount_WithActionAndResultTags()
    {
        // Arrange
        var measurements = new List<(string Instrument, long Value, KeyValuePair<string, object?>[] Tags)>();
        using var listener = BuildListener(measurements);

        // Act
        SecurityMetrics.RecordTwoFactorChange(SecurityMetrics.TurnedOnAction, SecurityMetrics.SuccessResult);

        // Assert
        measurements.ShouldContain(m =>
            m.Instrument == SecurityMetrics.TwoFactorChangeCountName &&
            m.Value == 1 &&
            m.Tags.Any(t => t.Key == "action" && (string?)t.Value == "turned_on") &&
            m.Tags.Any(t => t.Key == "result" && (string?)t.Value == "success"));
    }

    [Theory(DisplayName = "ResultOf should name each two-factor error")]
    [InlineData("TwoFactor.InvalidChallenge", "invalid_challenge", TestDisplayName = "Bad challenge")]
    [InlineData("TwoFactor.LockedOut", "locked_out", TestDisplayName = "Locked")]
    [InlineData("TwoFactor.IncorrectCode", "wrong_code", TestDisplayName = "Wrong code")]
    [InlineData("TwoFactor.IncorrectPassword", "incorrect_password", TestDisplayName = "Wrong password")]
    [InlineData("TwoFactor.AlreadyOn", "already_on", TestDisplayName = "Already on")]
    [InlineData("TwoFactor.NoPendingKey", "no_pending_key", TestDisplayName = "No pending key")]
    [InlineData("TwoFactor.NotOn", "not_on", TestDisplayName = "Not on")]
    [InlineData("TwoFactor.UserNotFound", "user_not_found", TestDisplayName = "No user")]
    [InlineData("Something.Else", "error", TestDisplayName = "Anything else")]
    public void ResultOf_ShouldNameTheError(string errorCode, string expected)
    {
        // Arrange
        var error = Error.Failure(errorCode, "test");

        // Act
        var result = SecurityMetrics.ResultOf(error);

        // Assert
        result.ShouldBe(expected);
    }
}