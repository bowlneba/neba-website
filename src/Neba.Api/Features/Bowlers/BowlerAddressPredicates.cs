using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.Bowlers;

/// <summary>A living bowler with each address filter worked out. Query use only.</summary>
internal sealed record BowlerAddressState
{
    public required Bowler Bowler { get; init; }

    public required bool IsUnverified { get; init; }

    public required bool HasNoAddress { get; init; }

    public required bool IsMarkedCannotBeVerified { get; init; }

    public required bool IsVerified { get; init; }

    public required bool IsNotSent { get; init; }
}

// The one place the address filters are defined, so the list, the counts and the detail cannot drift.
internal static class BowlerAddressPredicates
{
    extension(IQueryable<Bowler> bowlers)
    {
        /// <summary>Leaves out deceased bowlers and classifies the rest as of <paramref name="now"/>.</summary>
        public IQueryable<BowlerAddressState> ClassifyAddresses(DateTimeOffset now)
        {
            // A send still pending this long never ran, so it counts as not sent.
            var staleBefore = now - Bowler.PendingSendCutoff;

            return bowlers
                .Where(bowler => !bowler.IsDeceased)
                .Select(bowler => new
                {
                    Bowler = bowler,
                    // A region-only address has an empty street and counts as no address.
                    HasAddress = bowler.Address != null && bowler.Address.Street != "",
                    HasCoordinates = bowler.Address != null && bowler.Address.Coordinates != null
                })
                .Select(row => new BowlerAddressState
                {
                    Bowler = row.Bowler,
                    HasNoAddress = !row.HasAddress,
                    IsUnverified = row.HasAddress && !row.HasCoordinates && !row.Bowler.AddressCannotBeVerified,
                    IsMarkedCannotBeVerified = row.HasAddress && !row.HasCoordinates && row.Bowler.AddressCannotBeVerified,
                    IsVerified = row.HasAddress && row.HasCoordinates,
                    IsNotSent = row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.Failed
                        || row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.TooLong
                        || row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.ChangedInSoftware
                        || (row.Bowler.SoftwareAddressStatus == SoftwareAddressStatus.Pending
                            && row.Bowler.SoftwareAddressStatusAt < staleBefore)
                });
        }
    }

    extension(IQueryable<BowlerAddressState> states)
    {
        public IQueryable<BowlerAddressState> Matching(BowlerAddressFilter filter)
        {
            ArgumentNullException.ThrowIfNull(filter);

            return filter switch
            {
                _ when filter == BowlerAddressFilter.Unverified => states.Where(state => state.IsUnverified),
                _ when filter == BowlerAddressFilter.NoAddress => states.Where(state => state.HasNoAddress),
                _ when filter == BowlerAddressFilter.CannotBeVerified => states.Where(state => state.IsMarkedCannotBeVerified),
                _ when filter == BowlerAddressFilter.NotSent => states.Where(state => state.IsNotSent),
                _ when filter == BowlerAddressFilter.Verified => states.Where(state => state.IsVerified),
                _ => states
            };
        }
    }
}
