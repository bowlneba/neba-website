namespace Neba.Api.Features.TaxReporting;

/// <summary>A result with nothing to report beyond its outcome.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
    "Major Code Smell",
    "S2094:Classes should not be empty",
    Justification = "Stands in for no value in FilerReply<TValue>, whose value is a reference type.")]
internal sealed record FilerDone;
