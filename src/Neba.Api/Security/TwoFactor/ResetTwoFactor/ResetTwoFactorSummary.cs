using FastEndpoints;

namespace Neba.Api.Security.TwoFactor.ResetTwoFactor;

internal sealed class ResetTwoFactorSummary : Summary<ResetTwoFactorEndpoint>
{
    public ResetTwoFactorSummary()
    {
        Summary = "Resets another user's two-factor sign-in.";
        Description = "For someone who lost their device. Deletes the authenticator key and recovery codes, ends the sessions of that user, emails them and posts a staff alert. Never your own account; only an Admin may reset an Admin. Requires the System.EditUser permission.";

        Response(204, "Reset, or there was nothing to reset.");
        Response(400, "The user ID is not a valid ULID.");
        Response(401, "No valid bearer token provided.");
        Response(403, "Missing permission, your own account, or an Admin target when you are not an Admin.");
    }
}