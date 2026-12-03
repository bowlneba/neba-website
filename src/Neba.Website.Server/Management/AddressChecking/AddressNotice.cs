namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>Why the last save or send did not finish.</summary>
public sealed record AddressNotice(string? Heading, string Text, bool OfferReload = false);
