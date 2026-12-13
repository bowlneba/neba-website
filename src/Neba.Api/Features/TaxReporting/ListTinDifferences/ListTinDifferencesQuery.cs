using Neba.Api.Messaging;

namespace Neba.Api.Features.TaxReporting.ListTinDifferences;

/// <summary>Asks for the bowlers whose Software record differs, whatever the tax year. Not cached.</summary>
internal sealed record ListTinDifferencesQuery : IQuery<IReadOnlyCollection<TinDifferenceDto>>;
