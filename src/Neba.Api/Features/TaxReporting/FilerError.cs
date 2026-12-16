namespace Neba.Api.Features.TaxReporting;

/// <summary>The vendor's error code and field name. Never its message.</summary>
internal sealed record FilerError(string? Code, string? Field);
