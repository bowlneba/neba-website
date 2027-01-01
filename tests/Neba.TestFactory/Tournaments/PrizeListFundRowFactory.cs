using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListFundRowFactory
{
    internal static PrizeListFundRow Create(
        int place = 1,
        BowlerId? bowlerId = null,
        string name = "Dana Ruiz",
        string legalName = "Daniela Marie Ruiz",
        string? usbcId = "2210-55107",
        int? qualifyingTotal = 1187,
        decimal amount = 100m,
        bool isScholarship = false)
        => new(place, bowlerId ?? BowlerId.New(), name, legalName, usbcId, qualifyingTotal, amount, isScholarship);
}
