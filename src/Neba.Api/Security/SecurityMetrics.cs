using System.Diagnostics;
using System.Diagnostics.Metrics;

using ErrorOr;

using Neba.Api.Security.TwoFactor;

namespace Neba.Api.Security;

internal static class SecurityMetrics
{
    private const string ResultTagName = "result";
    private const string MethodTagName = "method";
    private const string ActionTagName = "action";

    internal const string MeterName = "Neba.Security";
    internal const string ResetRequestCountName = "neba.security.password_reset.request.count";
    internal const string PasswordChangeCountName = "neba.security.password_change.count";
    internal const string TwoFactorSignInCountName = "neba.security.two_factor.sign_in.count";
    internal const string TwoFactorChangeCountName = "neba.security.two_factor.change.count";

    internal const string SuccessResult = "success";
    internal const string SetupStartedAction = "setup_started";
    internal const string TurnedOnAction = "turned_on";
    internal const string TurnedOffAction = "turned_off";
    internal const string CodesReplacedAction = "codes_replaced";
    internal const string ResetAction = "reset";
    internal const string CodeVerifiedAction = "code_verified";

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> ResetRequestCount
        = Meter.CreateCounter<long>(
            ResetRequestCountName,
            description: "Counts password reset requests by outcome (sent, cooldown, unknown_email).");

    private static readonly Counter<long> PasswordChangeCount
        = Meter.CreateCounter<long>(
            PasswordChangeCountName,
            description: "Counts change-password attempts by outcome.");

    private static readonly Counter<long> TwoFactorSignInCount
        = Meter.CreateCounter<long>(
            TwoFactorSignInCountName,
            description: "Counts second sign-in steps by outcome and method (app, recovery_code).");

    private static readonly Counter<long> TwoFactorChangeCount
        = Meter.CreateCounter<long>(
            TwoFactorChangeCountName,
            description: "Counts changes to two-factor sign-in by action and outcome.");

    public static void RecordTwoFactorSignIn(string result, bool isRecoveryCode)
        => TwoFactorSignInCount.Add(1, new TagList
        {
            { ResultTagName, result },
            { MethodTagName, isRecoveryCode ? "recovery_code" : "app" }
        });

    public static void RecordTwoFactorChange(string action, string result)
        => TwoFactorChangeCount.Add(1, new TagList { { ActionTagName, action }, { ResultTagName, result } });

    /// <summary>The metric tag for a two-factor error.</summary>
    public static string ResultOf(Error error)
        => error.Code switch
        {
            var code when code == TwoFactorErrors.InvalidChallenge.Code => "invalid_challenge",
            var code when code == TwoFactorErrors.LockedOut.Code => "locked_out",
            var code when code == TwoFactorErrors.IncorrectCode.Code => "wrong_code",
            var code when code == TwoFactorErrors.IncorrectPassword.Code => "incorrect_password",
            var code when code == TwoFactorErrors.AlreadyOn.Code => "already_on",
            var code when code == TwoFactorErrors.NoPendingKey.Code => "no_pending_key",
            var code when code == TwoFactorErrors.NotOn.Code => "not_on",
            var code when code == TwoFactorErrors.UserNotFound.Code => "user_not_found",
            _ => "error"
        };

    public static void RecordResetRequest(string result)
        => ResetRequestCount.Add(1, new TagList { { ResultTagName, result } });

    public static void RecordPasswordChange(string result)
        => PasswordChangeCount.Add(1, new TagList { { ResultTagName, result } });
}