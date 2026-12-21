using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.TaxBandits;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.TaxBandits;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxBanditsFilingStatusTests
{
    [Theory(DisplayName = "Each filing status should map, and an unseen one to Unrecognized")]
    [InlineData("Created", "Draft", TestDisplayName = "Created")]
    [InlineData("TRANSMITTED", "Transmitted", TestDisplayName = "Transmitted")]
    [InlineData("SENT_TO_AGENCY", "Transmitted", TestDisplayName = "Sent to agency")]
    [InlineData("Accepted", "Accepted", TestDisplayName = "Accepted")]
    [InlineData("Rejected", "Rejected", TestDisplayName = "Rejected")]
    [InlineData("Deleted", "Deleted", TestDisplayName = "Deleted")]
    [InlineData("ACCEPTED_WITH_ERRORS", "Unrecognized", TestDisplayName = "Accepted with errors")]
    [InlineData("YET_TO_RETRANSMIT", "Unrecognized", TestDisplayName = "Yet to retransmit")]
    [InlineData(null, "Unrecognized", TestDisplayName = "Missing")]
    public void Filing_ShouldTranslate(string? status, string expected)
    {
        // Arrange & Act
        var mapped = TaxBanditsFilingStatus.Filing(status);

        // Assert
        mapped.ToString().ShouldBe(expected);
    }

    [Theory(DisplayName = "Each online access status should map, and an unseen one to nothing")]
    [InlineData("Created", 1, TestDisplayName = "Created")]
    [InlineData("ORDER_RECIEVED", 2, TestDisplayName = "Vendor spelling")]
    [InlineData("Order Created", 2, TestDisplayName = "Order created")]
    [InlineData("EMAIL_SENT", 3, TestDisplayName = "Email sent")]
    [InlineData("PDF_VIEWED", 3, TestDisplayName = "PDF viewed")]
    [InlineData("SOMETHING", null, TestDisplayName = "Unseen")]
    public void OnlineAccess_ShouldTranslate(string status, int? expected)
    {
        // Arrange & Act
        var mapped = TaxBanditsFilingStatus.OnlineAccess(status);

        // Assert
        (mapped?.Value).ShouldBe(expected);
    }

    [Theory(DisplayName = "Each mailing status should map, and an unseen one to nothing")]
    [InlineData("Created", 1, TestDisplayName = "Created")]
    [InlineData("ORDER_CREATED", 2, TestDisplayName = "Ordered")]
    [InlineData("DELIVERED", 2, TestDisplayName = "Delivered")]
    [InlineData("LOST", null, TestDisplayName = "Unseen")]
    public void Mailing_ShouldTranslate(string status, int? expected)
    {
        // Arrange & Act
        var mapped = TaxBanditsFilingStatus.Mailing(status);

        // Assert
        (mapped?.Value).ShouldBe(expected);
    }

    [Theory(DisplayName = "Each consent status should map, and an unseen one to nothing")]
    [InlineData("Consented", 2, TestDisplayName = "Consented")]
    [InlineData("Not Yet Consented", 1, TestDisplayName = "Not yet")]
    [InlineData("Declined", null, TestDisplayName = "Unseen")]
    public void Consent_ShouldTranslate(string status, int? expected)
    {
        // Arrange & Act
        var mapped = TaxBanditsFilingStatus.Consent(status);

        // Assert
        (mapped?.Value).ShouldBe(expected);
    }

    [Theory(DisplayName = "Each delivery should be written as TaxBandits names it")]
    [InlineData("OnlineAccess", "ONLINE_ACCESS", TestDisplayName = "Online")]
    [InlineData("PostalOnly", "POSTAL_ONLY", TestDisplayName = "Postal")]
    [InlineData("PostalAndOnline", "POSTAL_AND_ONLINE", TestDisplayName = "Both")]
    public void Distribution_ShouldName(string delivery, string expected)
    {
        // Arrange
        var method = delivery switch
        {
            "OnlineAccess" => DeliveryMethod.OnlineAccess,
            "PostalOnly" => DeliveryMethod.PostalOnly,
            _ => DeliveryMethod.PostalAndOnline,
        };

        // Act
        var name = TaxBanditsFilingStatus.Distribution(method);

        // Assert
        name.ShouldBe(expected);
    }

    [Theory(DisplayName = "Only a well-shaped code and a listed field should pass")]
    [InlineData("F00-000001", "TIN", "F00-000001", "TIN", TestDisplayName = "Both good")]
    [InlineData("F00-000001", "payeeref", "F00-000001", "PayeeRef", TestDisplayName = "Field in other case")]
    [InlineData("has a space", "Zebulon", null, null, TestDisplayName = "Both bad")]
    [InlineData("523-45-6789", "OtherIncome", null, "OtherIncome", TestDisplayName = "Digits as a code")]
    [InlineData("R00-000185", "Address.ZipCd", "R00-000185", "ZipCd", TestDisplayName = "Field under its parent")]
    [InlineData("R00-000185", "Recipient.Address.City", "R00-000185", "City", TestDisplayName = "Field two levels down")]
    [InlineData("R00-000185", "Address.Zebulon", "R00-000185", null, TestDisplayName = "Unlisted field under a listed parent")]
    public void Error_ShouldKeepOnlyListed(string code, string field, string? keptCode, string? keptField)
    {
        // Arrange
        var sent = new WireError { Id = code, Name = field, Message = "Zebulon 523-45-6789" };

        // Act
        var error = TaxBanditsFilingStatus.Error(sent);

        // Assert
        error.ShouldNotBeNull();
        error.Code.ShouldBe(keptCode);
        error.Field.ShouldBe(keptField);
    }
}