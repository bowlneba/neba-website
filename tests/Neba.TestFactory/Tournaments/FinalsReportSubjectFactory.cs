using ErrorOr;

using Neba.Api.Features.Tournaments;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Features.Tournaments.Domain.FinalsCuts;
using Neba.Api.Features.Tournaments.FinalsReports;

namespace Neba.TestFactory.Tournaments;

public static class FinalsReportSubjectFactory
{
    public const int ValidFinalists = 12;

    /// <summary>A tournament with every squad scored, its finalists seeded and no match play yet.</summary>
    internal static FinalsReportSubject Create(
        TournamentStatus? status = null,
        TournamentType? tournamentType = null,
        DateOnly? startDate = null,
        FinalsFormat? finalsFormat = null,
        FinalsMatchPlay? matchPlay = null,
        ErrorOr<FinalsCutReading>? cut = null,
        int finalists = ValidFinalists)
    {
        var start = startDate ?? FinalsCutReadingFactory.ValidStartDate;
        var type = tournamentType ?? TournamentType.Singles;

        return new(
            new QualifyingTournament(
                TournamentId.New(), status ?? TournamentStatus.Scheduled, type, start, 5, 6m, 5m, [], finalsFormat),
            matchPlay ?? FinalsMatchPlay.Create([], []),
            cut ?? Reading(finalists, type, start));
    }

    internal static FinalsCutReading Reading(
        int finalists = ValidFinalists,
        TournamentType? tournamentType = null,
        DateOnly? startDate = null,
        bool projected = false,
        int unknown = 0)
        => FinalsCutReadingFactory.Create(
            cut: FinalsCutFactory.Create() with
            {
                FinalistCount = finalists,
                IsProjected = projected,
                UnknownCount = unknown,
                Seeds = projected
                    ? []
                    : [.. Enumerable.Range(1, finalists)
                        .Select(n => new FinalsSeed(n, FinalsCutFieldFactory.Id(n), null))],
            },
            startDate: startDate,
            tournamentType: tournamentType);

    internal static TournamentReportHeading Heading(DateOnly? startDate = null)
        => new(
            "Summer Singles",
            "Sample Lanes",
            startDate ?? FinalsCutReadingFactory.ValidStartDate,
            startDate ?? FinalsCutReadingFactory.ValidStartDate,
            null);

    internal static FinalsReportSubject Bogus(int? seed = null)
        => Create(finalists: new Bogus.Faker { Random = new Bogus.Randomizer(seed ?? Environment.TickCount) }
            .Random.Int(2, 64));
}
