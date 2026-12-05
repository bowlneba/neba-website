using Neba.Api.Contracts.Compliance;

namespace Neba.Api.Contracts.Security.GetUser;

/// <summary>A user account with the permission overrides set on it.</summary>
public sealed record UserDetailResponse
{
    /// <summary>The user's ID (ULID).</summary>
    /// <example>01JXXXXXXXXXXXXXXXXXXXXXXX</example>
    public required string UserId { get; init; }

    /// <summary>The user's email address.</summary>
    /// <example>director@bowlneba.com</example>
    [PersonalData]
    public required string Email { get; init; }

    /// <summary>Whether the user has confirmed their email (set their password).</summary>
    /// <example>true</example>
    public required bool EmailConfirmed { get; init; }

    /// <summary>Whether the user signs in with two factors.</summary>
    /// <example>false</example>
    public required bool TwoFactorEnabled { get; init; }

    /// <summary>Changes each time the account changes. Send it back with an edit.</summary>
    /// <example>8a2c1f4e-5b7d-4c0a-9e31-6f2b8d4a7c19</example>
    public required string Version { get; init; }

    /// <summary>The roles assigned to the user.</summary>
    /// <example>["Webmaster"]</example>
    public required IReadOnlyCollection<string> Roles { get; init; }

    /// <summary>Permission values granted to the user regardless of role.</summary>
    /// <example>["News.CreateArticle"]</example>
    public required IReadOnlyCollection<string> AddedPermissions { get; init; }

    /// <summary>Permission values withheld from the user even when a role grants them.</summary>
    /// <example>["Tournaments.DeleteTournament"]</example>
    public required IReadOnlyCollection<string> RemovedPermissions { get; init; }
}