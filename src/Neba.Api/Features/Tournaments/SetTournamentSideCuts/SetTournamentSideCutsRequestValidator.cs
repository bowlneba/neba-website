using FastEndpoints;

using FluentValidation;

using Neba.Api.Contracts.Tournaments.SetTournamentSideCuts;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

namespace Neba.Api.Features.Tournaments.SetTournamentSideCuts;

internal sealed class SetTournamentSideCutsRequestValidator
    : Validator<SetTournamentSideCutsRequest>
{
    private const int MaxSideCuts = 20;

    public SetTournamentSideCutsRequestValidator()
    {
        RuleFor(r => r.Id)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("SetTournamentSideCutsRequest.IdRequired")
            .WithMessage("Tournament ID is required.")
            .Length(26)
            .WithErrorCode("SetTournamentSideCutsRequest.IdInvalidLength")
            .WithMessage("Tournament ID must be a 26-character ULID.")
            .Must(BowlerIdFormat.IsUlid)
            .WithErrorCode("SetTournamentSideCutsRequest.IdInvalidFormat")
            .WithMessage("Tournament ID must be a 26-character ULID.");

        RuleFor(r => r.SideCuts)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithErrorCode("SetTournamentSideCutsRequest.SideCutsRequired")
            .WithMessage("Side cuts are required.")
            .Must(sideCuts => sideCuts.Count <= MaxSideCuts)
            .WithErrorCode("SetTournamentSideCutsRequest.TooManySideCuts")
            .WithMessage($"At most {MaxSideCuts} side cuts may be set.");

        RuleForEach(r => r.SideCuts)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithErrorCode("SetTournamentSideCutsRequest.SideCutRequired")
            .WithMessage("A side cut entry must not be null.")
            .ChildRules(sideCut =>
            {
                sideCut.RuleFor(s => s.SideCutId)
                    .Cascade(CascadeMode.Stop)
                    .NotEmpty()
                    .WithErrorCode("SetTournamentSideCutsRequest.SideCutIdRequired")
                    .WithMessage("Side cut ID is required.")
                    .Must(id => id.Length == 26 && BowlerIdFormat.IsUlid(id))
                    .WithErrorCode("SetTournamentSideCutsRequest.SideCutIdInvalidFormat")
                    .WithMessage("Side cut ID must be a 26-character ULID.");

                sideCut.RuleFor(s => s.Priority)
                    .InclusiveBetween(1, TournamentSideCut.MaxPriority)
                    .WithErrorCode("SetTournamentSideCutsRequest.PriorityOutOfRange")
                    .WithMessage($"Priority must be from 1 to {TournamentSideCut.MaxPriority}.");

                sideCut.RuleFor(s => s.Ratio)
                    .InclusiveBetween(1, TournamentSideCut.MaxRatio)
                    .WithErrorCode("SetTournamentSideCutsRequest.RatioOutOfRange")
                    .WithMessage($"Ratio must be from 1 to {TournamentSideCut.MaxRatio}.");
            });
    }
}
