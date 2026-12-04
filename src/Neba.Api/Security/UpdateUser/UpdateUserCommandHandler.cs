using System.Security.Claims;

using ErrorOr;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using Neba.Api.Contracts.Security;
using Neba.Api.Database;
using Neba.Api.Messaging;
using Neba.Api.Security.Domain;

namespace Neba.Api.Security.UpdateUser;

internal sealed class UpdateUserCommandHandler(
    SecurityDbContext securityDbContext,
    ILogger<UpdateUserCommandHandler> logger)
    : ICommandHandler<UpdateUserCommand, Updated>
{
    public async Task<ErrorOr<Updated>> HandleAsync(UpdateUserCommand command, CancellationToken cancellationToken)
    {
        if (command.UserId == command.CallerUserId)
        {
            return UpdateUserErrors.CannotEditOwnAccount;
        }

        // The connection retries on failure, so a transaction has to run inside the execution strategy.
        var strategy = securityDbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(ct => ReplaceOverridesAsync(command, ct), cancellationToken);
    }

    private async Task<ErrorOr<Updated>> ReplaceOverridesAsync(UpdateUserCommand command, CancellationToken cancellationToken)
    {
        securityDbContext.ChangeTracker.Clear();

        await using var transaction = await securityDbContext.Database.BeginTransactionAsync(cancellationToken);

        // An update that changes nothing locks the user's row until commit, so a second save waits here and then
        // reads what the first one wrote. The concurrency stamp stays as it is: a new one would fail a sign-in,
        // sign-out or password change that is saving the same user.
        var locked = await securityDbContext.Users
            .Where(u => u.Id == command.UserId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.ConcurrencyStamp, u => u.ConcurrencyStamp), cancellationToken);

        if (locked == 0)
        {
            return UpdateUserErrors.UserNotFound;
        }

        var emailConfirmed = await securityDbContext.Users
            .Where(u => u.Id == command.UserId)
            .Select(u => u.EmailConfirmed)
            .SingleAsync(cancellationToken);

        var roles = await securityDbContext.UserRoles
            .Where(userRole => userRole.UserId == command.UserId)
            .Join(securityDbContext.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name!)
            .ToListAsync(cancellationToken);

        if (roles.Contains(Roles.Admin, StringComparer.Ordinal))
        {
            return UpdateUserErrors.AdminOverridesNotAllowed;
        }

        var stored = await securityDbContext.UserClaims
            .Where(c => c.UserId == command.UserId
                && (c.ClaimType == Permissions.ClaimType || c.ClaimType == Permissions.DeniedClaimType))
            .ToListAsync(cancellationToken);

        var previous = UserPermissionOverrides.FromStoredClaims(stored.Select(c => c.ToClaim()));

        if (!string.Equals(
            UserAccountVersion.Compute(emailConfirmed, roles, previous), command.Version, StringComparison.Ordinal))
        {
            return UpdateUserErrors.UserChanged;
        }

        var requested = UserPermissionOverrides.Create(command.AddedPermissions, command.RemovedPermissions);

        if (requested.IsError)
        {
            return requested.Errors;
        }

        var notHeld = requested.Value.GainsOver(previous)
            .Where(permission => !command.CallerPermissions.Contains(permission))
            .Order(StringComparer.Ordinal)
            .ToList();

        if (notHeld.Count > 0)
        {
            return UpdateUserErrors.PermissionNotHeld(notHeld);
        }

        if (requested.Value.Added.SetEquals(previous.Added) && requested.Value.Removed.SetEquals(previous.Removed))
        {
            return Result.Updated;
        }

        // One SaveChanges: the replace is all-or-nothing, so a failure can't leave a half-applied set.
        RemoveStale(requested.Value, stored);

        AddMissing(command.UserId, Permissions.ClaimType, requested.Value.Added, stored);
        AddMissing(command.UserId, Permissions.DeniedClaimType, requested.Value.Removed, stored);

        await securityDbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var added = string.Join(", ", requested.Value.Added.Order(StringComparer.Ordinal));
        var removed = string.Join(", ", requested.Value.Removed.Order(StringComparer.Ordinal));

        logger.LogPermissionOverridesUpdated(command.UserId, command.CallerUserId, added, removed);

        return Result.Updated;
    }

    private void RemoveStale(UserPermissionOverrides requested, IEnumerable<IdentityUserClaim<Ulid>> stored)
    {
        var stale = stored.Where(claim =>
            !(claim.ClaimType == Permissions.ClaimType ? requested.Added : requested.Removed).Contains(claim.ClaimValue!));

        foreach (var claim in stale)
        {
            securityDbContext.UserClaims.Remove(claim);
        }
    }

    private void AddMissing(
        Ulid userId, string claimType, IReadOnlySet<string> wanted, IReadOnlyCollection<IdentityUserClaim<Ulid>> stored)
    {
        var missing = wanted.Where(value => !stored.Any(c => c.ClaimType == claimType && c.ClaimValue == value));

        foreach (var value in missing)
        {
            securityDbContext.UserClaims.Add(
                new IdentityUserClaim<Ulid> { UserId = userId, ClaimType = claimType, ClaimValue = value });
        }
    }
}

internal static partial class UpdateUserCommandHandlerLogMessages
{
    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Permission overrides for user {UserId} set by {CallerUserId}: added [{Added}], removed [{Removed}]")]
    public static partial void LogPermissionOverridesUpdated(
        this ILogger<UpdateUserCommandHandler> logger, Ulid userId, Ulid callerUserId, string added, string removed);
}