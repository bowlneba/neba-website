using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using FastEndpoints;

using Neba.Api.ErrorHandling;

namespace Neba.Api.Tests;

internal static class FastEndpointsErrorFormat
{
    // FastEndpoints settings are process-wide, and only the first host to call UseFastEndpoints applies its own.
    // Set production's error format before any test, so responses do not depend on which host started first.
    [ModuleInitializer]
    [SuppressMessage("Usage", "CA2255:The ModuleInitializer attribute should not be used in libraries",
        Justification = "A test assembly, where it runs once before any test.")]
    internal static void UseProductionErrorFormat()
        => new Config().Errors.ConfigureErrorHandling();
}