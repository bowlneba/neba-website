using Neba.Api.Features.Tournaments.UpdateOilPattern;
using Neba.Api.Kegel;
using Neba.TestFactory.Kegel;

namespace Neba.TestFactory.Tournaments;

public static class UpdatedOilPatternFactory
{
    internal static UpdatedOilPattern Create(IReadOnlyCollection<KegelWarning>? warnings = null)
        => new() { Warnings = warnings ?? [] };

    internal static IReadOnlyCollection<UpdatedOilPattern> Bogus(int count, int? seed = null)
        => [.. Enumerable.Range(0, count).Select(index => Create(KegelWarningFactory.Bogus(1, seed + index)))];
}
