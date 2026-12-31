using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListSideRowFactory
{
    internal static PrizeListSideRow Create(
        string kind = "HighQualifier",
        string? ballReason = null,
        BowlerId? bowlerId = null,
        string name = "Dana Ruiz",
        string legalName = "Daniela Marie Ruiz",
        string? usbcId = "2210-55107",
        int? qualifyingTotal = 1187,
        string? sideCutName = null,
        decimal? amount = 75m,
        bool isScholarship = false)
        => new(
            kind, ballReason, bowlerId ?? BowlerId.New(), name, legalName, usbcId, qualifyingTotal, sideCutName,
            kind == "Ball" ? null : amount, isScholarship);
}
