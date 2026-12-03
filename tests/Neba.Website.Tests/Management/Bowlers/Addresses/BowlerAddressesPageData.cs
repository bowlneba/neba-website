using Neba.Api.Contracts.Bowlers.GetBowlerAddress;
using Neba.Api.Contracts.Bowlers.ListBowlerAddresses;
using Neba.Api.Features.Bowlers.Domain;
using Neba.TestFactory.Bowlers;

namespace Neba.Website.Tests.Management.Bowlers.Addresses;

/// <summary>Rows and the records behind them, for the page's tests.</summary>
internal static class BowlerAddressesPageData
{
    public static BowlerAddressListItemResponse Row(string name = "Doe, John", string? usbcId = null)
        => BowlerAddressListItemResponseFactory.Create(bowlerId: BowlerId.New(), bowlerName: name, usbcId: usbcId);

    /// <summary>A record with an address that is not yet verified, for <paramref name="row"/>.</summary>
    public static BowlerAddressResponse Unverified(BowlerAddressListItemResponse row)
        => BowlerAddressResponseFactory.Create(bowlerId: new BowlerId(row.BowlerId), bowlerName: row.BowlerName)
            with
        { Latitude = null, Longitude = null };

    /// <summary>Sets up one list of <paramref name="rows"/> and a record for each.</summary>
    public static void SetupAll(this BowlerAddressesHost host, params BowlerAddressListItemResponse[] rows)
    {
        host.SetupRows(rows);

        foreach (var row in rows)
        {
            host.SetupBowler(Unverified(row));
        }
    }

    public static string Query(string bowlerId, string filter = "unverified") => "?filter=" + filter + "&bowler=" + bowlerId;
}
