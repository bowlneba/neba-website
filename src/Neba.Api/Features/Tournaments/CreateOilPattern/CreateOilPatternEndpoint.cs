using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.OilPatterns;
using Neba.Api.Contracts.OilPatterns.CreateOilPattern;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Features.Tournaments.CreateOilPattern;

internal sealed class CreateOilPatternEndpoint(Messaging.ICommandHandler<CreateOilPatternCommand, CreatedOilPattern> commandHandler)
    : Endpoint<CreateOilPatternRequest, CreatedOilPatternResponse>
{
    private readonly Messaging.ICommandHandler<CreateOilPatternCommand, CreatedOilPattern> _commandHandler = commandHandler;

    public override void Configure()
    {
        Post(string.Empty);
        Group<OilPatternsEndpointGroup>();

        Options(options => options
            .WithVersionSet("OilPatterns")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.CreateOilPatterns.PolicyName);

        Description(description => description
            .WithName("CreateOilPattern")
            .WithTags("Admin")
            .Produces<CreatedOilPatternResponse>(StatusCodes.Status201Created)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(CreateOilPatternRequest req, CancellationToken ct)
    {
        var input = req.OilPattern;

        var command = new CreateOilPatternCommand
        {
            Name = input.Name,
            Length = input.Length,
            Volume = input.Volume,
            LeftRatio = input.LeftRatio,
            RightRatio = input.RightRatio,
            KegelId = input.KegelId
        };

        var result = await _commandHandler.HandleAsync(command, ct);

        if (result.IsError)
        {
            if (result.FirstError.Type == ErrorType.Conflict)
            {
                AddError(result.FirstError.Description);
                await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);
                // Stryker disable once Statement
                return;
            }

            foreach (var error in result.Errors)
            {
                AddError(error.Description);
            }

            await Send.ErrorsAsync(StatusCodes.Status422UnprocessableEntity, ct);
            // Stryker disable once Statement
            return;
        }

        var response = new CreatedOilPatternResponse
        {
            OilPatternId = result.Value.Id.Value.ToString(),
            Name = result.Value.Name,
            Length = result.Value.Length,
            LengthCategory = result.Value.LengthCategory.Name,
            RatioCategory = result.Value.RatioCategory.Name,
            Warnings = [.. result.Value.Warnings.Select(warning => new OilPatternKegelWarningResponse
            {
                Code = warning.Code,
                KegelName = warning.KegelName
            })]
        };

        // Stryker disable once Statement
        await Send.CreatedAtAsync(
            "GetOilPatternRecord",
            routeValues: new { oilPatternId = response.OilPatternId },
            responseBody: response,
            cancellation: ct);
    }
}