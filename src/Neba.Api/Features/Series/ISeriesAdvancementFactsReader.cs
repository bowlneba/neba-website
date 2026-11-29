using Neba.Api.Features.Bowlers.Domain;
using Neba.Api.Features.Series.Domain;

using SeriesAggregate = Neba.Api.Features.Series.Domain.Series;

namespace Neba.Api.Features.Series;

/// <summary>
/// Composes <see cref="AdvancementFacts"/> for a Series. An interface so the run can be tested with fixed facts.
/// </summary>
internal interface ISeriesAdvancementFactsReader
{
    Task<AdvancementFacts> ReadAsync(SeriesAggregate series, CancellationToken cancellationToken);

    /// <summary>Also reads the sort name of a bowler the operation is about to add, who may have none of the other ties to the Series.</summary>
    Task<AdvancementFacts> ReadAsync(SeriesAggregate series, BowlerId joining, CancellationToken cancellationToken);
}