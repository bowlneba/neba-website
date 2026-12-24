using Neba.Api.Features.Fines.Domain;

namespace Neba.Api.Features.Fines;

internal static class BowlerFineQueries
{
    extension(IQueryable<BowlerFine> fines)
    {
        /// <summary>Newest tournament first, then by name. The ID keeps equal rows from moving between pages.</summary>
        public IOrderedQueryable<BowlerFine> InListOrder()
            => fines
                .OrderByDescending(fine => fine.GivenTournament.StartDate)
                .ThenBy(fine => fine.Bowler.Name.LastName)
                .ThenBy(fine => fine.Bowler.Name.FirstName)
                .ThenBy(fine => fine.Id);

        public IQueryable<BowlerFineDto> SelectDto()
            => fines.Select(fine => new BowlerFineDto
            {
                Id = fine.Id,
                BowlerId = fine.BowlerId,
                BowlerName = fine.Bowler.Name,
                FineTemplateId = fine.FineTemplateId,
                Name = fine.Name,
                Amount = fine.Amount,
                Note = fine.Note,
                Status = fine.Status,
                GivenTournamentId = fine.GivenTournamentId,
                GivenTournamentName = fine.GivenTournament.Name,
                GivenTournamentStartDate = fine.GivenTournament.StartDate,
                GivenSquadId = fine.GivenSquadId,
                GivenSquadStartsAt = fine.GivenSquad == null ? (DateTimeOffset?)null : fine.GivenSquad.BowlingDateTimeUtc,
                PaidOn = fine.PaidOn,
                PaidTournamentId = fine.PaidTournamentId,
                PaidTournamentName = fine.PaidTournament == null ? null : fine.PaidTournament.Name,
                PaidSquadId = fine.PaidSquadId,
                PaidSquadStartsAt = fine.PaidSquad == null ? (DateTimeOffset?)null : fine.PaidSquad.BowlingDateTimeUtc,
                WaiveReason = fine.WaiveReason,
                Version = fine.Version,
            });
    }
}
