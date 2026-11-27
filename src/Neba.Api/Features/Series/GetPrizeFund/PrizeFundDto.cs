namespace Neba.Api.Features.Series.GetPrizeFund;

internal sealed record PrizeFundDto(int Version, int ExpectedPositionCount, int? FinalistCount, IReadOnlyList<PrizeFundRowDto> Positions);
