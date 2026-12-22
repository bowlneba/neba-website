using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.UpdateOilPattern;
using Neba.Api.Features.Tournaments.Domain;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.UpdateOilPattern;

internal sealed class UpdateOilPatternEndpoint(
    Messaging.ICommandHandler<UpdateOilPatternCommand, UpdatedOilPattern> commandHandler)
    : Endpoint<UpdateOilPatternRequest, UpdatedOilPatternResponse>
{
    public override void Configure()
    {
        Put("{oilPatternId}");
        Group<OilPatternsEndpointGroup>();

        Options(options => options
            .WithVersionSet("OilPatterns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.EditOilPatterns.PolicyName);

        Description(description => description
            .WithName("UpdateOilPattern")
            .WithTags("Admin")
            .Produces<UpdatedOilPatternResponse>(StatusCodes.Status200OK)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status404NotFound)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(UpdateOilPatternRequest req, CancellationToken ct)
    {
        var input = req.OilPattern;

        var result = await commandHandler.HandleAsync(
            new UpdateOilPatternCommand
            {
                OilPatternId = new OilPatternId(req.OilPatternId),
                Version = req.Version,
                Name = input.Name,
                Length = input.Length,
                Volume = input.Volume,
                LeftRatio = input.LeftRatio,
                RightRatio = input.RightRatio,
                KegelId = input.KegelId
            }, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.NotFound)
            {
                await Send.NotFoundAsync(ct);
                // Stryker disable once Statement
                return;
            }

            foreach (var error in result.Errors)
            {
                AddError(error.Description);
            }

            await Send.ErrorsAsync(
                result.FirstError.Type == ErrorType.Conflict
                    ? StatusCodes.Status409Conflict
                    : StatusCodes.Status422UnprocessableEntity,
                ct);
            // Stryker disable once Statement
            return;
        }

        // Stryker disable once Statement
        await Send.OkAsync(new UpdatedOilPatternResponse
        {
            Warnings = [.. result.Value.Warnings.Select(warning => new OilPatternKegelWarningResponse
            {
                Code = warning.Code,
                KegelName = warning.KegelName
            })]
        }, ct);
    }
}
