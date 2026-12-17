using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.TaxReporting.SetScholarships;
using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.TaxReporting.SetScholarships;

internal sealed class SetScholarshipsEndpoint(Messaging.ICommandHandler<SetScholarshipsCommand, Updated> commandHandler)
    : Endpoint<SetScholarshipsRequest>
{
    public override void Configure()
    {
        Put("{year}/earnings/{bowlerId}/scholarships");
        Group<TaxYearsEndpointGroup>();

        Options(options => options
            .WithVersionSet("TaxReporting")
            .MapToApiVersion(new ApiVersion(1, 0)));

        // No recent code: the mark sends nothing and can be undone.
        Policies(PermissionCatalog.FileTaxReturns.PolicyName);
        PreProcessor<NoStorePreProcessor<SetScholarshipsRequest>>();

        Description(description => description
            .WithName("SetScholarships")
            .WithTags("Admin")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(SetScholarshipsRequest req, CancellationToken ct)
    {
        var result = await commandHandler.HandleAsync(new SetScholarshipsCommand
        {
            Year = req.Year,
            BowlerId = new BowlerId(req.BowlerId),
            Marks = [.. req.Scholarships.Marks.Select(mark =>
                new ScholarshipMark(new TournamentId(mark.TournamentId), mark.IsScholarship))]
        }, ct);

        if (result.IsError)
        {
            await TinMatchingResultSender.SendAsync(
                result.Errors, error => AddError(error), Send.ErrorsAsync, Send.NotFoundAsync, ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.NoContentAsync(ct);
    }
}
