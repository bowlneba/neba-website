using Neba.Api.Messaging;

namespace Neba.Api.Features.Memberships.ListMembershipYears;

/// <summary>Asks for the membership years staff can pick, newest first. Not cached.</summary>
internal sealed record ListMembershipYearsQuery : IQuery<IReadOnlyCollection<MembershipYearDto>>;
