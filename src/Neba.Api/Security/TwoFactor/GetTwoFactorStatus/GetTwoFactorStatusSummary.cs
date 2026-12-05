using System.Net.Mime;

using FastEndpoints;

using Neba.Api.Contracts.Security.GetTwoFactorStatus;

namespace Neba.Api.Security.TwoFactor.GetTwoFactorStatus;

internal sealed class GetTwoFactorStatusSummary : Summary<GetTwoFactorStatusEndpoint>
{
    public GetTwoFactorStatusSummary()
    {
        Summary = "Returns the current user's two-factor sign-in status.";
        Description = "Reports whether two-factor sign-in is on and how many recovery codes are left.";

        Response(200, "The status.",
            contentType: MediaTypeNames.Application.Json,
            example: new GetTwoFactorStatusResponse
            {
                IsEnabled = true,
                RecoveryCodesRemaining = 10
            });

        Response(401, "No valid bearer token provided.");
    }
}