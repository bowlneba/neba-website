namespace Neba.Api.Kegel;

internal sealed class KegelSettings
{
    public const string SectionName = "Kegel";

    public Uri BaseAddress { get; init; } = null!;

    public bool Enabled { get; init; } = true;
}
