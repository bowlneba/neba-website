namespace Neba.Api.Features.TaxReporting.Domain;

/// <summary>
/// The two hashes a check belongs to: the legal name with the SSN, which the status follows, and the SSN alone,
/// which the tries follow.
/// </summary>
internal sealed record TinFingerprint(string PairHash, string SsnHash);
