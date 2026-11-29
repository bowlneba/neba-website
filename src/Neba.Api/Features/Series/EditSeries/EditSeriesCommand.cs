using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Features.Storage.Domain;
using Neba.Api.Features.Tournaments.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.EditSeries;

internal sealed record EditSeriesCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }
    public required Ulid CallerUserId { get; init; }
    public required string Name { get; init; }
    public StoredFile? Logo { get; init; }
    public required IReadOnlyList<SeriesStageDefinition> Stages { get; init; }

    /// <summary>The tournament that dates the point list. Null means the last Qualifying tournament.</summary>
    public TournamentId? PointsListTournamentId { get; init; }

    /// <summary>Confirms that changing the points tournament may reset an Official point list.</summary>
    public bool ConfirmResetPointsList { get; init; }

    /// <summary>Null removes the Finale (refused while locked).</summary>
    public SeriesFinaleDefinition? Finale { get; init; }
}