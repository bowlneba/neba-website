using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.CheckAllUnverifiedTins;

/// <summary>Queues the checks. The result is how many bowlers were queued.</summary>
internal sealed record CheckAllUnverifiedTinsCommand : ICommand<int>
{
    public required int Year { get; init; }
}
