using Bogus;

using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.TestFactory.Fines;

/// <summary>
/// Builds fines through the domain, so no invalid state can be made. The bowler, template and tournaments must be
/// saved first, as with <c>RegistrationFactory</c>.
/// </summary>
public static class BowlerFineFactory
{
    public const string ValidWaiveReason = "Borrowed a shirt for the finals.";

    public static BowlerFine Create(
        BowlerId? bowlerId = null,
        FineTemplate? template = null,
        decimal? amount = null,
        string? note = null,
        TournamentId? givenTournamentId = null,
        SquadId? givenSquadId = null)
    {
        template ??= FineTemplateFactory.Create();

        var facts = FineTournamentFactsFactory.Create(
            id: givenTournamentId,
            squadIds: givenSquadId is { } squad ? [squad] : null);

        var given = BowlerFine.Give(
            bowlerId ?? BowlerId.New(),
            isBowlerDeceased: false,
            template,
            amount ?? template.DefaultAmount,
            note,
            facts,
            givenSquadId,
            FineTournamentFactsFactory.ValidEndDate);

        return given.IsError ? throw Failure("give", given.FirstError) : given.Value;
    }

    public static BowlerFine CreatePaid(
        BowlerFine? fine = null,
        DateOnly? paidOn = null,
        TournamentId? tournamentId = null,
        SquadId? squadId = null)
    {
        fine ??= Create();
        var day = paidOn ?? FineTournamentFactsFactory.ValidEndDate;

        SquadId[] squads = squadId is { } squad ? [squad] : [];
        var paidAt = tournamentId is { } id
            ? FineTournamentFactsFactory.Create(id: id, startDate: day, endDate: day, squadIds: squads)
            : null;

        var paid = fine.RecordPayment(day, paidAt, squadId, givenTournamentStart: day, today: day);

        return paid.IsError ? throw Failure("pay", paid.FirstError) : fine;
    }

    public static BowlerFine CreateWaived(BowlerFine? fine = null, string? reason = null)
    {
        fine ??= Create();

        var waived = fine.Waive(reason ?? ValidWaiveReason);

        return waived.IsError ? throw Failure("waive", waived.FirstError) : fine;
    }

    public static IReadOnlyCollection<BowlerFine> Bogus(int count, int? seed = null)
    {
        var faker = new Faker();
        if (seed.HasValue) faker.Random = new Randomizer(seed.Value);

        return [.. FineTemplateFactory.Bogus(count, seed).Select(template => Create(
            template: template,
            amount: faker.Random.Int(1, 20) * 5m))];
    }

    private static InvalidOperationException Failure(string action, Error error)
        => new($"Failed to {action} a fine: {error.Description}");
}
