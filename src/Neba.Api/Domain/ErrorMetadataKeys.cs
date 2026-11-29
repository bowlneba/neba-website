namespace Neba.Api.Domain;

internal static class ErrorMetadataKeys
{
    /// <summary>Marks an error whose description names people, so telemetry records its code instead.</summary>
    public const string ContainsPersonalData = "ContainsPersonalData";
}