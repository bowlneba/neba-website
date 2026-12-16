using Hangfire.Common;

using Neba.Api.BackgroundJobs;
using Neba.Api.Features.TaxReporting.CheckFiledEarnings;
using Neba.Api.Features.TaxReporting.Domain;
using Neba.Api.Features.TaxReporting.FileTaxReturns;
using Neba.Api.Features.TaxReporting.OrderRequiredMail;
using Neba.Api.Features.TaxReporting.PollConsent;
using Neba.Api.Features.TaxReporting.PrepareTaxReturns;
using Neba.Api.Features.TaxReporting.RefreshTaxReturnStatus;
using Neba.TestFactory.Attributes;

namespace Neba.Api.Tests.Features.TaxReporting;

[UnitTest]
[Component("TaxReporting")]
public sealed class TaxFilingJobTests
{
    [Fact(DisplayName = "Every filing job should carry NoAutomaticRetry and only ids")]
    public void Jobs_ShouldNotRetry_AndCarryOnlyIds()
    {
        // Arrange
        Type[] jobs =
        [
            typeof(PrepareTaxReturnsJob), typeof(FileTaxReturnsJob), typeof(RefreshTaxReturnStatusJob),
            typeof(PollConsentJob), typeof(OrderRequiredMailJob), typeof(CheckFiledEarningsJob),
        ];

        // Act
        var unmarked = jobs.Where(job => !job.IsDefined(typeof(NoAutomaticRetryAttribute), inherit: false));
        var arguments = jobs.SelectMany(job => job.GetProperties())
            .Where(property => property.Name != nameof(IBackgroundJob.JobName))
            .Select(property => property.PropertyType);

        // Assert
        unmarked.ShouldBeEmpty();
        arguments.ShouldAllBe(type => type == typeof(TaxFilingId));
    }

    [Fact(DisplayName = "A job's TaxFilingId should survive Hangfire serialization")]
    public void TaxFilingId_ShouldSurviveSerialization()
    {
        // Arrange
        var job = new FileTaxReturnsJob(TaxFilingId.New());

        // Act
        var copy = SerializationHelper.Deserialize<FileTaxReturnsJob>(
            SerializationHelper.Serialize(job, SerializationOption.User), SerializationOption.User);

        // Assert
        copy.ShouldBe(job);
    }
}
