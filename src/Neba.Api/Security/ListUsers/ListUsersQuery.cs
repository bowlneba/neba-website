using Neba.Api.Messaging;

namespace Neba.Api.Security.ListUsers;

internal sealed record ListUsersQuery
    : IQuery<PagedResult<UserSummaryDto>>, IPaginationQuery
{
    /// <summary>Text to find in an email address or a role name, or null for everyone.</summary>
    public string? Search { get; init; }

    /// <summary>Keeps only confirmed or only unconfirmed accounts, or null for both.</summary>
    public bool? EmailConfirmed { get; init; }

    /// <inheritdoc />
    public int Page { get; init; }

    /// <inheritdoc />
    public int PageSize { get; init; }
}