using ErrorOr;

using Neba.Api.Features.Series.Domain;
using Neba.Api.Messaging;

namespace Neba.Api.Features.Series.MakeFinaleOfficial;

internal sealed record MakeFinaleOfficialCommand
    : ICommand<Updated>
{
    public required SeriesId SeriesId { get; init; }

    public required int Version { get; init; }

    /// <summary>Amounts that override the prize fund; empty to pay the prize fund.</summary>
    public required IReadOnlyList<SeriesPayoutAmountDefinition> Amounts { get; init; }

    public required IReadOnlyCollection<string> CallerPermissions { get; init; }
}
