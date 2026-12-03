using Neba.Website.Server.Management.AddressChecking;

namespace Neba.TestFactory.Management;

public static class AddressNoticeFactory
{
    public const string ValidText = "The save may or may not have gone through. Reload to check.";
    public const bool ValidOfferReload = false;

    public static AddressNotice Create(string? heading = null, string? text = null, bool? offerReload = null)
        => new(heading, text ?? ValidText, offerReload ?? ValidOfferReload);
}
