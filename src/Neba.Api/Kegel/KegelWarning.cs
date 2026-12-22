namespace Neba.Api.Kegel;

/// <summary>Something staff should know about a saved Kegel ID.</summary>
public sealed record KegelWarning(string Code, string? KegelName = null);
