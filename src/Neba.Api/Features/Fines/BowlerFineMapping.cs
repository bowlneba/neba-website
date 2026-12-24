using Neba.Api.Contracts.Fines;

namespace Neba.Api.Features.Fines;

internal static class BowlerFineMapping
{
    extension(BowlerFineDto fine)
    {
        public BowlerFineResponse ToResponse()
            => new()
            {
                Id = fine.Id.Value.ToString(),
                BowlerId = fine.BowlerId.Value.ToString(),
                BowlerName = fine.BowlerName.ToListName(),
                FineTemplateId = fine.FineTemplateId.Value.ToString(),
                Name = fine.Name,
                Amount = fine.Amount,
                Note = fine.Note,
                Status = fine.Status.Name,
                GivenTournamentId = fine.GivenTournamentId.Value.ToString(),
                GivenTournamentName = fine.GivenTournamentName,
                GivenTournamentStartDate = fine.GivenTournamentStartDate,
                GivenSquadId = fine.GivenSquadId?.Value.ToString(),
                GivenSquadStartsAt = InEasternTime(fine.GivenSquadStartsAt),
                PaidOn = fine.PaidOn,
                PaidTournamentId = fine.PaidTournamentId?.Value.ToString(),
                PaidTournamentName = fine.PaidTournamentName,
                PaidSquadId = fine.PaidSquadId?.Value.ToString(),
                PaidSquadStartsAt = InEasternTime(fine.PaidSquadStartsAt),
                WaiveReason = fine.WaiveReason,
                Version = fine.Version
            };
    }

    private static DateTimeOffset? InEasternTime(DateTimeOffset? value)
        => value is { } instant ? TimeZoneInfo.ConvertTime(instant, EasternTimeZone.Instance) : null;
}
