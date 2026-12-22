using FastEndpoints;

using Neba.Api.Contracts.Tournaments.SetTournamentOilPattern;

namespace Neba.Api.Features.Tournaments.SetTournamentOilPattern;

internal sealed class SetTournamentOilPatternSummary : Summary<SetTournamentOilPatternEndpoint>
{
    public SetTournamentOilPatternSummary()
    {
        Summary = "Sets a tournament's oil pattern.";
        Description = "Replaces the tournament's oil pattern and sets when bowlers may see it. Allowed whatever the " +
                      "tournament's status. Requires the Tournaments.SetLanePattern permission.";

        ExampleRequest = new SetTournamentOilPatternRequest
        {
            Id = "01JSTX1234567890ABCDEFGHIK",
            Pattern = new SetTournamentOilPatternInput
            {
                OilPatternId = "01JSTX1234567890ABCDEFGHIM",
                RevealDateTime = new DateTimeOffset(2027, 1, 15, 23, 0, 0, TimeSpan.Zero),
            },
        };

        Response(204, "Oil pattern set.");
        Response<Microsoft.AspNetCore.Http.HttpValidationProblemDetails>(400, "Tournament ID or oil pattern ID failed structural validation.", "application/problem+json");
        Response(401, "No valid bearer token provided.");
        Response(403, "Authenticated user does not have the Tournaments.SetLanePattern permission.");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(404, "Tournament was not found.", "application/problem+json");
        Response<Microsoft.AspNetCore.Mvc.ProblemDetails>(409, "The specified oil pattern was not found, or another change to the tournament's oil pattern is still running.", "application/problem+json");
    }
}
