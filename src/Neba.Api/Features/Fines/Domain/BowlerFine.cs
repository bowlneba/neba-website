using System.Diagnostics.CodeAnalysis;

using ErrorOr;

using Neba.Api.Contracts.Compliance;
using Neba.Api.Domain;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Fines.Domain;

/// <summary>One fine given to one bowler at a tournament.</summary>
public sealed class BowlerFine : AggregateRoot
{
    private BowlerFine() { }

    /// <summary>The fine's ID.</summary>
    public BowlerFineId Id { get; private init; }
    /// <summary>Who was fined.</summary>
    public BowlerId BowlerId { get; private init; }
    /// <summary>Which fine from the list it is.</summary>
    public FineTemplateId FineTemplateId { get; private set; }

    /// <summary>The template's name when the fine was given or last changed. A later rename leaves it alone.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>What the bowler owes, or paid.</summary>
    public decimal Amount { get; private set; }

    /// <summary>What staff wrote about it.</summary>
    [PrivateData]
    public string? Note { get; private set; }

    /// <summary>Whether it is still owed.</summary>
    public FineStatus Status { get; private set; } = FineStatus.Unpaid;

    /// <summary>The tournament it was given at.</summary>
    public TournamentId GivenTournamentId { get; private init; }
    /// <summary>The squad it was given on, if one.</summary>
    public SquadId? GivenSquadId { get; private set; }

    /// <summary>The day it was paid.</summary>
    public DateOnly? PaidOn { get; private set; }

    /// <summary>Where it was paid; null for a payment between tournaments.</summary>
    public TournamentId? PaidTournamentId { get; private set; }

    /// <summary>The squad it was paid on; null for the finals, or between tournaments.</summary>
    public SquadId? PaidSquadId { get; private set; }

    /// <summary>Why the bowler was let off.</summary>
    [PrivateData]
    public string? WaiveReason { get; private set; }

    /// <summary>Row version; a save over someone else's change is refused.</summary>
    public uint Version { get; internal set; }

    // EF-only navigations for the foreign keys in BowlerFineConfiguration.
    internal Bowler Bowler { get; init; } = null!;
    internal Tournament GivenTournament { get; init; } = null!;
    internal Squad? GivenSquad { get; init; }
    internal Tournament? PaidTournament { get; init; }
    internal Squad? PaidSquad { get; init; }

    [SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters", Justification = "Each parameter is a separate fact an invariant checks; a parameter object would only hide the count.")]
    internal static ErrorOr<BowlerFine> Give(
        BowlerId bowlerId, bool isBowlerDeceased, FineTemplate template, decimal amount, string? note,
        FineTournamentFacts tournament, SquadId? squadId, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(tournament);

        var takesFines = tournament.EnsureTakesFines(today);
        if (takesFines.IsError)
        {
            return takesFines.Errors;
        }

        if (isBowlerDeceased)
        {
            return BowlerFineErrors.BowlerNotSelectable;
        }

        if (template.IsRetired)
        {
            return BowlerFineErrors.TemplateRetired;
        }

        var fine = new BowlerFine
        {
            Id = BowlerFineId.New(),
            BowlerId = bowlerId,
            GivenTournamentId = tournament.Id,
        };
        var set = fine.SetDetails(template, amount, note, tournament, squadId);

        return set.IsError ? set.Errors : fine;
    }

    /// <summary>Changes an unpaid fine. It may keep a template retired since, but not move to a retired one.</summary>
    internal ErrorOr<Updated> Change(
        FineTemplate template, decimal amount, string? note, FineTournamentFacts givenTournament, SquadId? squadId)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(givenTournament);

        return template switch
        {
            _ when Status != FineStatus.Unpaid => BowlerFineErrors.NotUnpaid(Status),
            { IsRetired: true } when template.Id != FineTemplateId => BowlerFineErrors.TemplateRetired,
            _ => SetDetails(template, amount, note, givenTournament, squadId),
        };
    }

    /// <summary>Marks an unpaid fine paid in full.</summary>
    /// <param name="paidOn">The day it was paid.</param>
    /// <param name="paidAt">The tournament it was paid at, or null for a payment between tournaments.</param>
    /// <param name="squadId">The squad it was paid on, or null for the finals or between tournaments.</param>
    /// <param name="givenTournamentStart">The first day it could have been paid.</param>
    /// <param name="today">The current Eastern date.</param>
    internal ErrorOr<Updated> RecordPayment(
        DateOnly paidOn, FineTournamentFacts? paidAt, SquadId? squadId, DateOnly givenTournamentStart, DateOnly today)
    {
        if (Status != FineStatus.Unpaid)
        {
            return BowlerFineErrors.NotUnpaid(Status);
        }

        if (paidAt is null && squadId is not null)
        {
            return BowlerFineErrors.SquadNeedsTournament;
        }

        if (paidAt is not null)
        {
            var takesPayments = paidAt.EnsureTakesPayments(today);
            if (takesPayments.IsError)
            {
                return takesPayments.Errors;
            }

            var hasSquad = paidAt.EnsureHasSquad(squadId);
            if (hasSquad.IsError)
            {
                return hasSquad.Errors;
            }

            if (paidOn < paidAt.StartDate || paidOn > paidAt.EndDate)
            {
                return BowlerFineErrors.PaidOutsideTournament(paidAt.StartDate, paidAt.EndDate);
            }
        }

        if (paidOn > today)
        {
            return BowlerFineErrors.PaidInFuture;
        }

        if (paidOn < givenTournamentStart)
        {
            return BowlerFineErrors.PaidBeforeGiven(givenTournamentStart);
        }

        Status = FineStatus.Paid;
        PaidOn = paidOn;
        PaidTournamentId = paidAt?.Id;
        PaidSquadId = squadId;

        return Result.Updated;
    }

    /// <summary>Makes a paid fine owed again.</summary>
    /// <param name="paidTournamentStatus">The status of the tournament it was paid at; null for none.</param>
    internal ErrorOr<Updated> UndoPayment(TournamentStatus? paidTournamentStatus)
    {
        if (Status != FineStatus.Paid)
        {
            return BowlerFineErrors.NotPaid;
        }

        if (paidTournamentStatus == TournamentStatus.Completed)
        {
            return BowlerFineErrors.TournamentComplete;
        }

        Status = FineStatus.Unpaid;
        PaidOn = null;
        PaidTournamentId = null;
        PaidSquadId = null;

        return Result.Updated;
    }

    internal ErrorOr<Updated> Waive(string reason)
    {
        if (Status != FineStatus.Unpaid)
        {
            return BowlerFineErrors.NotUnpaid(Status);
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return BowlerFineErrors.WaiveReasonRequired;
        }

        Status = FineStatus.Waived;
        WaiveReason = reason.Trim();

        return Result.Updated;
    }

    internal ErrorOr<Success> EnsureCanDelete()
        => Status == FineStatus.Unpaid ? Result.Success : BowlerFineErrors.NotUnpaid(Status);

    private ErrorOr<Updated> SetDetails(
        FineTemplate template, decimal amount, string? note, FineTournamentFacts givenTournament, SquadId? squadId)
    {
        if (!FineAmount.IsValid(amount))
        {
            return BowlerFineErrors.AmountInvalid;
        }

        var hasSquad = givenTournament.EnsureHasSquad(squadId);
        if (hasSquad.IsError)
        {
            return hasSquad.Errors;
        }

        // Keeping the same template keeps the name the fine was given under.
        if (FineTemplateId != template.Id)
        {
            FineTemplateId = template.Id;
            Name = template.Name;
        }

        Amount = amount;
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        GivenSquadId = squadId;

        return Result.Updated;
    }
}