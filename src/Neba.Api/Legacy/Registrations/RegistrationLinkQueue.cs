using System.Data;

using Dapper;

using Hangfire;

namespace Neba.Api.Legacy.Registrations;

/// <summary>Queues the registration update that links a check-in to the membership bought with it.</summary>
internal static class RegistrationLinkQueue
{
    // The check-in that bought a membership usually syncs first and is saved without the link.
    public static async Task EnqueueAsync(
        IDbConnection legacyConnection, IBackgroundJobClient jobs, IReadOnlyCollection<int> legacyMembershipIds)
    {
        if (legacyMembershipIds.Count == 0)
        {
            return;
        }

#pragma warning disable DAP005
        var checkInIds = await legacyConnection.QueryAsync<int>(
            "SELECT Id FROM CheckIns WHERE MembershipDue_Id IN @Ids",
            new { Ids = legacyMembershipIds });
#pragma warning restore DAP005

        foreach (var checkInId in checkInIds)
        {
            jobs.Enqueue<RegistrationSyncJob>(job => job.UpsertAsync(checkInId, CancellationToken.None));
        }
    }
}
