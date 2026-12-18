namespace Neba.Api.Features.TaxReporting.GetTaxPay;

internal sealed record TaxPayCompletionDto(string CompletedByName, DateTimeOffset CompletedAtUtc);
