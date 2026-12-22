namespace Neba.Api.Kegel;

internal enum KegelCheckOutcome
{
    Matched,
    NameMismatch,
    NotChecked,
    NotFound,
    NotAPattern
}

internal sealed record KegelCheckResult(KegelCheckOutcome Outcome, string? KegelName = null);
