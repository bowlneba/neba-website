using Neba.Api.Features.Bowlers.Domain;

namespace Neba.Api.Features.TaxReporting;

/// <summary>
/// What a tax form would report for one bowler.
/// </summary>
internal sealed record TaxFormAmount(BowlerId BowlerId, Name Name, decimal Amount, bool HasSsnOnFile);
