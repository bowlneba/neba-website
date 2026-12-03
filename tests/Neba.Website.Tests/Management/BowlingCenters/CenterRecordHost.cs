using Bunit;

using Microsoft.Extensions.DependencyInjection;

using Neba.Api.Contracts.BowlingCenters;
using Neba.Api.Contracts.BowlingCenters.GetBowlingCenterRecord;
using Neba.Api.Contracts.BowlingCenters.SaveBowlingCenterAddress;
using Neba.Api.Contracts.Security;
using Neba.TestFactory.BowlingCenters;
using Neba.Website.Server.Management.BowlingCenters;

using Refit;

namespace Neba.Website.Tests.Management.BowlingCenters;

internal sealed class CenterRecordHost : AddressPageHost
{
    public const string Number = BowlingCenterFactory.ValidCertificationNumber;

    public CenterRecordHost() => Ctx.Services.AddSingleton(Api.Object);

    public Mock<IBowlingCentersApi> Api { get; } = new(MockBehavior.Strict);

    public void SignInAsViewer() => SignIn(Permissions.ViewBowlingCenters.PolicyName);

    public void SignInAsVerifier()
        => SignIn(Permissions.ViewBowlingCenters.PolicyName, Permissions.VerifyBowlingCenterAddress.PolicyName);

    public void SetupRecord(BowlingCenterRecordResponse record)
        => SetupRecord(record.CertificationNumber, Responses.Ok(record));

    /// <summary>The loads return <paramref name="responses"/> in order, then repeat the last.</summary>
    public void SetupRecord(string number, params IApiResponse<BowlingCenterRecordResponse>[] responses)
    {
        var queue = new Queue<IApiResponse<BowlingCenterRecordResponse>>(responses);
        Api.Setup(x => x.GetBowlingCenterRecordAsync(number, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => queue.Count > 1 ? queue.Dequeue() : queue.Peek());
    }

    public List<SaveBowlingCenterAddressRequest> SetupSave(string number, Func<Task<IApiResponse>> respond)
    {
        var requests = new List<SaveBowlingCenterAddressRequest>();
        Api.Setup(x => x.SaveBowlingCenterAddressAsync(
                number, It.IsAny<SaveBowlingCenterAddressRequest>(), It.IsAny<CancellationToken>()))
            .Returns((string _, SaveBowlingCenterAddressRequest request, CancellationToken _) =>
            {
                requests.Add(request);
                return respond();
            });
        return requests;
    }

    public List<SaveBowlingCenterAddressRequest> SetupSave(string number, IApiResponse response)
        => SetupSave(number, () => Task.FromResult(response));

    public IRenderedComponent<BowlingCenterRecord> Render(string number = Number)
        => Ctx.Render<BowlingCenterRecord>(p => p.Add(x => x.CertificationNumber, number));
}
