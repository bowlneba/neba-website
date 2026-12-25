using ErrorOr;

using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.Fines;

namespace Neba.Api.Tests.Features.Fines.Domain;

[UnitTest]
[Component("Fines")]
public sealed class BowlerFineTests
{
    private static readonly DateOnly Start = FineTournamentFactsFactory.ValidStartDate;
    private static readonly DateOnly End = FineTournamentFactsFactory.ValidEndDate;

    private static ErrorOr<BowlerFine> Give(
        FineTemplate? template = null,
        decimal amount = 10m,
        string? note = null,
        FineTournamentFacts? tournament = null,
        SquadId? squadId = null,
        bool isDeceased = false,
        DateOnly? today = null)
        => BowlerFine.Give(
            BowlerId.New(), isDeceased, template ?? FineTemplateFactory.Create(), amount, note,
            tournament ?? FineTournamentFactsFactory.Create(), squadId, today ?? Start);

    [Fact(DisplayName = "Give should copy the template's name and keep the amount asked for")]
    public void Give_ShouldCopyNameAndAmount()
    {
        // Arrange
        var template = FineTemplateFactory.Create();
        var tournament = FineTournamentFactsFactory.Create();
        var squadId = tournament.SquadIds.First();

        // Act
        var result = Give(template, amount: 25m, note: "  No name.  ", tournament, squadId);

        // Assert
        var fine = result.Value;
        fine.Name.ShouldBe(template.Name);
        fine.FineTemplateId.ShouldBe(template.Id);
        fine.Amount.ShouldBe(25m);
        fine.Note.ShouldBe("No name.");
        fine.Status.ShouldBe(FineStatus.Unpaid);
        fine.GivenTournamentId.ShouldBe(tournament.Id);
        fine.GivenSquadId.ShouldBe(squadId);
    }

    [Fact(DisplayName = "Give should keep a blank note as none")]
    public void Give_ShouldKeepNoNote_WhenNoteIsBlank()
    {
        // Arrange

        // Act
        var result = Give(note: "   ");

        // Assert
        result.Value.Note.ShouldBeNull();
    }

    [Fact(DisplayName = "Give should refuse before the tournament starts")]
    public void Give_ShouldRefuse_WhenTournamentNotStarted()
    {
        // Arrange

        // Act
        var result = Give(today: Start.AddDays(-1));

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TournamentNotStarted);
    }

    [Fact(DisplayName = "Give should refuse a deceased bowler")]
    public void Give_ShouldRefuse_WhenBowlerIsDeceased()
    {
        // Arrange

        // Act
        var result = Give(isDeceased: true);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.BowlerNotSelectable);
    }

    [Fact(DisplayName = "Give should refuse a retired template")]
    public void Give_ShouldRefuse_WhenTemplateIsRetired()
    {
        // Arrange
        var template = FineTemplateFactory.Create(isRetired: true);

        // Act
        var result = Give(template);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TemplateRetired);
    }

    [Fact(DisplayName = "Give should refuse an invalid amount")]
    public void Give_ShouldRefuse_WhenAmountIsInvalid()
    {
        // Arrange

        // Act
        var result = Give(amount: 0m);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.AmountInvalid);
    }

    [Fact(DisplayName = "Give should refuse a squad from another tournament")]
    public void Give_ShouldRefuse_WhenSquadIsElsewhere()
    {
        // Arrange

        // Act
        var result = Give(squadId: SquadId.New());

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.SquadNotInTournament);
    }

    [Fact(DisplayName = "Change should keep the name the fine was given under for the same template")]
    public void Change_ShouldKeepOldName_WhenTemplateIsTheSame()
    {
        // Arrange
        var template = FineTemplateFactory.Create();
        var fine = BowlerFineFactory.Create(template: template);
        _ = template.Update("Renamed", template.Description, template.DefaultAmount, isRetired: false);

        // Act
        var result = fine.Change(template, 15m, "Note", FineTournamentFactsFactory.Create(), squadId: null);

        // Assert
        result.IsError.ShouldBeFalse();
        fine.Name.ShouldBe(FineTemplateFactory.ValidName);
        fine.Amount.ShouldBe(15m);
    }

    [Fact(DisplayName = "Change should take the new template's name")]
    public void Change_ShouldTakeNewName_WhenTemplateIsAnother()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();
        var other = FineTemplateFactory.Create(name: "Late arrival");

        // Act
        _ = fine.Change(other, 15m, note: null, FineTournamentFactsFactory.Create(), squadId: null);

        // Assert
        fine.Name.ShouldBe("Late arrival");
        fine.FineTemplateId.ShouldBe(other.Id);
    }

    [Fact(DisplayName = "Change should let a fine keep a template retired since")]
    public void Change_ShouldSucceed_WhenKeptTemplateIsRetired()
    {
        // Arrange
        var template = FineTemplateFactory.Create();
        var fine = BowlerFineFactory.Create(template: template);
        _ = template.Update(template.Name, template.Description, template.DefaultAmount, isRetired: true);

        // Act
        var result = fine.Change(template, 15m, note: null, FineTournamentFactsFactory.Create(), squadId: null);

        // Assert
        result.IsError.ShouldBeFalse();
    }

    [Fact(DisplayName = "Change should refuse to move a fine to a retired template")]
    public void Change_ShouldRefuse_WhenNewTemplateIsRetired()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();
        var retired = FineTemplateFactory.Create(name: "Old", isRetired: true);

        // Act
        var result = fine.Change(retired, 15m, note: null, FineTournamentFactsFactory.Create(), squadId: null);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TemplateRetired);
    }

    [Theory(DisplayName = "A payment at a tournament should fall within its dates")]
    [InlineData(-1, false, TestDisplayName = "Day before")]
    [InlineData(0, true, TestDisplayName = "First day")]
    [InlineData(1, true, TestDisplayName = "Last day")]
    [InlineData(2, false, TestDisplayName = "Day after")]
    public void RecordPayment_ShouldKeepToTournamentDates(int daysFromStart, bool accepted)
    {
        // Arrange
        var fine = BowlerFineFactory.Create();
        var paidAt = FineTournamentFactsFactory.Create();

        // Act
        var result = fine.RecordPayment(Start.AddDays(daysFromStart), paidAt, null, Start.AddDays(-30), End.AddDays(30));

        // Assert
        result.IsError.ShouldBe(!accepted);
    }

    [Theory(DisplayName = "A payment date should be neither in the future nor before the fine was given")]
    [InlineData(-1, "BowlerFine.PaidOn.BeforeGiven", TestDisplayName = "Before given")]
    [InlineData(0, null, TestDisplayName = "Day given")]
    [InlineData(5, null, TestDisplayName = "Today")]
    [InlineData(6, "BowlerFine.PaidOn.InFuture", TestDisplayName = "Tomorrow")]
    public void RecordPayment_ShouldKeepDateInRange_WhenNoTournament(int daysFromStart, string? expected)
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = fine.RecordPayment(Start.AddDays(daysFromStart), null, null, Start, Start.AddDays(5));

        // Assert
        (result.IsError ? result.FirstError.Code : null).ShouldBe(expected);
    }

    [Fact(DisplayName = "A payment on a squad should record the tournament and squad")]
    public void RecordPayment_ShouldRecordSquad()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();
        var paidAt = FineTournamentFactsFactory.Create();
        var squadId = paidAt.SquadIds.First();

        // Act
        var result = fine.RecordPayment(Start, paidAt, squadId, Start, Start);

        // Assert
        result.IsError.ShouldBeFalse();
        fine.Status.ShouldBe(FineStatus.Paid);
        fine.PaidOn.ShouldBe(Start);
        fine.PaidTournamentId.ShouldBe(paidAt.Id);
        fine.PaidSquadId.ShouldBe(squadId);
    }

    [Fact(DisplayName = "A payment in the finals should record no squad")]
    public void RecordPayment_ShouldRecordNoSquad_WhenFinals()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();
        var paidAt = FineTournamentFactsFactory.Create();

        // Act
        _ = fine.RecordPayment(End, paidAt, null, Start, End);

        // Assert
        fine.PaidTournamentId.ShouldBe(paidAt.Id);
        fine.PaidSquadId.ShouldBeNull();
    }

    [Fact(DisplayName = "A squad without its tournament should be refused")]
    public void RecordPayment_ShouldRefuse_WhenSquadHasNoTournament()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = fine.RecordPayment(Start, null, SquadId.New(), Start, Start);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.SquadNeedsTournament);
    }

    [Fact(DisplayName = "A payment at a completed tournament should be refused")]
    public void RecordPayment_ShouldRefuse_WhenTournamentIsComplete()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();
        var paidAt = FineTournamentFactsFactory.Create(status: TournamentStatus.Completed);

        // Act
        var result = fine.RecordPayment(Start, paidAt, null, Start, Start);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.TournamentComplete);
    }

    [Theory(DisplayName = "A payment should be undone unless its tournament is complete")]
    [InlineData("Scheduled", true, TestDisplayName = "Scheduled")]
    [InlineData("Truncated", true, TestDisplayName = "Truncated")]
    [InlineData("Cancelled", true, TestDisplayName = "Cancelled")]
    [InlineData(null, true, TestDisplayName = "No tournament")]
    [InlineData("Completed", false, TestDisplayName = "Completed")]
    public void UndoPayment_ShouldFollowTournamentStatus(string? status, bool accepted)
    {
        // Arrange
        var fine = BowlerFineFactory.CreatePaid();

        // Act
        var result = fine.UndoPayment(status is null ? null : TournamentStatus.FromName(status));

        // Assert
        result.IsError.ShouldBe(!accepted);
        fine.Status.ShouldBe(accepted ? FineStatus.Unpaid : FineStatus.Paid);
        fine.PaidOn.HasValue.ShouldBe(!accepted);
    }

    [Fact(DisplayName = "Undoing the payment of an unpaid fine should be refused")]
    public void UndoPayment_ShouldRefuse_WhenNotPaid()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = fine.UndoPayment(null);

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.NotPaid);
    }

    [Fact(DisplayName = "Waive should keep the trimmed reason")]
    public void Waive_ShouldKeepReason()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = fine.Waive("  First time.  ");

        // Assert
        result.IsError.ShouldBeFalse();
        fine.Status.ShouldBe(FineStatus.Waived);
        fine.WaiveReason.ShouldBe("First time.");
    }

    [Fact(DisplayName = "Waive should need a reason")]
    public void Waive_ShouldRefuse_WhenReasonIsBlank()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = fine.Waive(" ");

        // Assert
        result.FirstError.ShouldBe(BowlerFineErrors.WaiveReasonRequired);
    }

    [Theory(DisplayName = "A paid or waived fine should refuse to be changed, paid, waived or deleted")]
    [InlineData(false, "This fine is already paid.", TestDisplayName = "Paid")]
    [InlineData(true, "This fine is already waived.", TestDisplayName = "Waived")]
    public void Actions_ShouldRefuse_WhenNotUnpaid(bool waived, string expected)
    {
        // Arrange
        var fine = waived ? BowlerFineFactory.CreateWaived() : BowlerFineFactory.CreatePaid();
        var facts = FineTournamentFactsFactory.Create();

        // Act
        var errors = new[]
        {
            fine.Change(FineTemplateFactory.Create(), 5m, null, facts, null).FirstError,
            fine.RecordPayment(Start, null, null, Start, Start).FirstError,
            fine.Waive("Reason").FirstError,
            fine.EnsureCanDelete().FirstError
        };

        // Assert
        errors.ShouldAllBe(error => error.Code == "BowlerFine.NotUnpaid" && error.Description == expected);
    }

    [Fact(DisplayName = "An unpaid fine should be deletable")]
    public void EnsureCanDelete_ShouldSucceed_WhenUnpaid()
    {
        // Arrange
        var fine = BowlerFineFactory.Create();

        // Act
        var result = fine.EnsureCanDelete();

        // Assert
        result.IsError.ShouldBeFalse();
    }
}