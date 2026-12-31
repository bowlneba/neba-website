using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments;

namespace Neba.TestFactory.Tournaments;

public static class PrizeListPlaceRowFactory
{
    internal static PrizeListPlaceRow Create(
        int place = 1,
        BowlerId? bowlerId = null,
        string name = "Alex Kim",
        string legalName = "Alexander James Kim",
        string? usbcId = "1042-18834",
        int? qualifyingTotal = 1121,
        int points = 100,
        decimal placeMoney = 1200m,
        decimal? titleEntryCash = null,
        bool championsEntry = false,
        bool isScholarship = false,
        PinTotal? played = null)
        => new(
            place, bowlerId ?? BowlerId.New(), name, legalName, usbcId, qualifyingTotal, points, placeMoney,
            titleEntryCash, championsEntry, isScholarship, played ?? new PinTotal(9, 2004));
}
