using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

internal static class TaxReportingErrors
{
    public static Error BowlerNotFound(BowlerId bowlerId)
        => Error.NotFound(
            code: "TaxReporting.Bowler.NotFound",
            description: "The specified bowler was not found.",
            metadata: new Dictionary<string, object> { { "BowlerId", bowlerId.ToString() } });
}
