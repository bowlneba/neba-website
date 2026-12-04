using Asp.Versioning;

using ErrorOr;

using FastEndpoints;
using FastEndpoints.AspVersioning;

using Neba.Api.Contracts.Security.CreateUser;

using PermissionCatalog = Neba.Api.Contracts.Security.Permissions;

namespace Neba.Api.Security.CreateUser;

internal sealed class CreateUserEndpoint(Messaging.ICommandHandler<CreateUserCommand, CreateUserResult> commandHandler)
    : Endpoint<CreateUserRequest, CreateUserResponse>
{
    private readonly Messaging.ICommandHandler<CreateUserCommand, CreateUserResult> _commandHandler = commandHandler;

    public override void Configure()
    {
        Post("users");
        Group<SecurityEndpointGroup>();

        Options(options => options
            .WithVersionSet("Security")
            .MapToApiVersion(new ApiVersion(1, 0)));

        Policies(PermissionCatalog.CreateUser.PolicyName);

        Description(description => description
            .WithName("CreateUser")
            .WithTags("Admin")
            .Produces<CreateUserResponse>(StatusCodes.Status201Created)
            .ProducesProblemDetails(StatusCodes.Status400BadRequest)
            .ProducesProblemDetails(StatusCodes.Status401Unauthorized)
            .ProducesProblemDetails(StatusCodes.Status403Forbidden)
            .ProducesProblemDetails(StatusCodes.Status409Conflict)
            .ProducesProblemDetails(StatusCodes.Status422UnprocessableEntity));
    }

    public override async Task HandleAsync(CreateUserRequest req, CancellationToken ct)
    {
        if (User.CallerUserId is null)
        {
            await Send.UnauthorizedAsync(ct);

            // Stryker disable once Statement
            return;
        }

        var command = new CreateUserCommand
        {
            Email = req.User.Email,
            Roles = req.User.Roles,
            UsbcId = req.User.UsbcId,
            PhoneNumber = req.User.PhoneNumber,
            AddedPermissions = req.User.AddedPermissions,
            RemovedPermissions = req.User.RemovedPermissions,
            CallerPermissions = User.CallerPermissions()
        };

        var result = await _commandHandler.HandleAsync(command, ct);

        if (result.IsSuccess)
        {
            // No "get this user" endpoint exists to point a Location header at — GetCurrentUser
            // resolves the caller's own profile from JWT claims, not the newly created user's, so
            // CreatedAtAsync would produce a misleading header. Send 201 with the body only.
            // Stryker disable once Statement
            await Send.ResponseAsync(
                new CreateUserResponse
                {
                    UserId = result.Value.UserId.ToString(),
                    RolesAssigned = result.Value.RolesAssigned,
                    PermissionOverridesApplied = result.Value.PermissionOverridesApplied
                },
                StatusCodes.Status201Created,
                ct);

            // Stryker disable once Statement
            return;
        }

        if (result.FirstError.Type == ErrorType.Forbidden)
        {
            await Send.ForbiddenAsync(ct);

            // Stryker disable once Statement
            return;
        }

        if (result.FirstError.Type == ErrorType.Conflict)
        {
            AddError(result.FirstError.Description);
            await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);

            // Stryker disable once Statement
            return;
        }

        foreach (var error in result.Errors)
            AddError(error.Description);

        await Send.ErrorsAsync(StatusCodes.Status422UnprocessableEntity, ct);
    }
}