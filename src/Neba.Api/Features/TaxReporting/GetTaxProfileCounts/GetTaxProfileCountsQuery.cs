using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.GetTaxProfileCounts;

/// <summary>Asks for how many bowlers differ from the Software. Not cached.</summary>
internal sealed record GetTaxProfileCountsQuery : IQuery<int>;
