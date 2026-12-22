namespace Neba.Api.Kegel;

/// <summary>Checks a pattern ID against Kegel's public library.</summary>
internal interface IKegelPatternLibrary
{
    Task<KegelCheckResult> CheckAsync(Guid kegelId, string name, CancellationToken cancellationToken);
}
