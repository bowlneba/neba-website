using EntityFramework.Exceptions.Common;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Neba.Api.Database;
using Neba.Api.Features.Fines.Domain;
using Neba.Api.Messaging;
using Neba.ServiceDefaults.Time;

namespace Neba.Api.Features.Fines.GiveFine;

internal sealed partial class GiveFineCommandHandler(
    AppDbContext appDbContext,
    TimeProvider timeProvider,
    ILogger<GiveFineCommandHandler> logger)
    : ICommandHandler<GiveFineCommand, BowlerFineId>
{
    public async Task<ErrorOr<BowlerFineId>> HandleAsync(
        GiveFineCommand command, CancellationToken cancellationToken)
    {
        var tournament = await appDbContext.ReadFineTournamentAsync(command.TournamentId, cancellationToken);
        if (tournament is null)
        {
            return BowlerFineErrors.TournamentNotFound(command.TournamentId);
        }

        var bowler = await appDbContext.Bowlers
            .AsNoTracking()
            .Where(b => b.Id == command.BowlerId)
            .Select(b => new { b.IsDeceased })
            .SingleOrDefaultAsync(cancellationToken);
        if (bowler is null)
        {
            return BowlerFineErrors.BowlerNotSelectable;
        }

        var template = await appDbContext.FineTemplates
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.Id == command.FineTemplateId, cancellationToken);
        if (template is null)
        {
            return BowlerFineErrors.TemplateNotFound;
        }

        var given = BowlerFine.Give(
            command.BowlerId, bowler.IsDeceased, template, command.Amount, command.Note, tournament, command.SquadId,
            NebaTime.DateOf(timeProvider.GetUtcNow()));
        if (given.IsError)
        {
            return given.Errors;
        }

        appDbContext.BowlerFines.Add(given.Value);

        try
        {
            await appDbContext.SaveChangesAsync(cancellationToken);
        }
        catch (ReferenceConstraintException exception)
        {
            // Staff deleted the fine from the list after the read above. A tournament, squad or bowler deleted in that
            // same moment gets this message too, which is accepted: it is rarer still, and nothing is saved.
            LogTemplateGoneDuringGive(exception, command.FineTemplateId);
            return BowlerFineErrors.TemplateNotFound;
        }

        return given.Value.Id;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "A fine left the list while it was being given: {FineTemplateId}.")]
    private partial void LogTemplateGoneDuringGive(Exception exception, FineTemplateId fineTemplateId);
}