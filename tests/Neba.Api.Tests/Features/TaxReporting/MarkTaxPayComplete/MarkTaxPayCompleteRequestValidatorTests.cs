using FluentValidation.TestHelper;

using Neba.Api.Features.TaxReporting.MarkTaxPayComplete;
using Neba.TestFactory.Attributes;
using Neba.TestFactory.TaxReporting;

namespace Neba.Api.Tests.Features.TaxReporting.MarkTaxPayComplete;

[UnitTest]
[Component("TaxReporting")]
public sealed class MarkTaxPayCompleteRequestValidatorTests
{
    private readonly MarkTaxPayCompleteRequestValidator _validator = new();

    [Theory(DisplayName = "Only a year from 2000 to 2100 should pass")]
    [InlineData(1999, false, TestDisplayName = "1999")]
    [InlineData(2000, true, TestDisplayName = "2000")]
    [InlineData(2100, true, TestDisplayName = "2100")]
    [InlineData(2101, false, TestDisplayName = "2101")]
    public async Task Validate_ShouldCheckYear(int year, bool valid)
    {
        // Arrange
        var request = MarkTaxPayCompleteRequestFactory.Create(year: year);

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.IsValid.ShouldBe(valid);
    }

#nullable disable
    [Fact(DisplayName = "A missing Completion should fail")]
    public async Task Validate_ShouldFail_WhenCompletionIsNull()
    {
        // Arrange
        var request = MarkTaxPayCompleteRequestFactory.Create() with { Completion = null };

        // Act
        var result = await _validator.TestValidateAsync(request, cancellationToken: TestContext.Current.CancellationToken);

        // Assert
        result.ShouldHaveValidationErrorFor(r => r.Completion).WithErrorCode("MarkTaxPayCompleteRequest.CompletionRequired");
    }
#nullable enable
}