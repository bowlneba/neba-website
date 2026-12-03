namespace Neba.Website.Server.Management.AddressChecking;

/// <summary>A state or province choice: staff see the name, the address keeps the code.</summary>
public sealed record RegionOption(string Code, string Name);
