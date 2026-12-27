using System.Net;
using System.Text;
using System.Text.Json;

using Refit;
using Refit.Testing;

namespace Neba.Website.Tests.TestSupport;

/// <summary>Builds Refit responses and disposes them with the host that owns this.</summary>
internal sealed class ApiResponses : IDisposable
{
    private readonly List<IDisposable> _owned = [];

    public IApiResponse<T> Ok<T>(T content)
        where T : class
        => Own(new StubApiResponse<T> { IsSuccessStatusCode = true, StatusCode = HttpStatusCode.OK, Content = content });

    /// <summary>A success with no body: 204 for a save, 202 for a resend.</summary>
    public IApiResponse Accepted(HttpStatusCode status = HttpStatusCode.NoContent)
        => Own(new StubApiResponse<object> { IsSuccessStatusCode = true, StatusCode = status });

    /// <summary>A 204 from a call that answers with a body only when something changed.</summary>
    public IApiResponse<T> NoContent<T>(HttpStatusCode status = HttpStatusCode.NoContent)
        where T : class
        => Own(new StubApiResponse<T> { IsSuccessStatusCode = true, StatusCode = status });

    /// <summary>A failure with no body. ApiExecutor gives 404 as NotFound and anything else as Failure.</summary>
    public IApiResponse<T> Failed<T>(HttpStatusCode status)
        where T : class
        => Own(new StubApiResponse<T> { IsSuccessStatusCode = false, StatusCode = status });

    public IApiResponse FailedWrite(HttpStatusCode status)
        => Own(new StubApiResponse<object> { IsSuccessStatusCode = false, StatusCode = status });

    /// <summary>Problem details: 409 becomes Conflict, 422 and 400 become Validation, 404 stays NotFound.</summary>
    public async Task<IApiResponse<T>> ProblemAsync<T>(HttpStatusCode status, string reason, string name = "generalErrors")
        where T : class
    {
        var error = await ExceptionAsync(status, [reason], name);
        return Own(new StubApiResponse<T> { IsSuccessStatusCode = false, StatusCode = status, Error = error });
    }

    public async Task<IApiResponse> ProblemWriteAsync(HttpStatusCode status, string reason)
        => await ProblemAsync<object>(status, reason);

    public async Task<IApiResponse> ProblemWriteAsync(HttpStatusCode status, IReadOnlyList<string> reasons)
    {
        var error = await ExceptionAsync(status, reasons, "generalErrors");
        return Own(new StubApiResponse<object> { IsSuccessStatusCode = false, StatusCode = status, Error = error });
    }

    private static async Task<ApiException> ExceptionAsync(HttpStatusCode status, IReadOnlyList<string> reasons, string name)
    {
        var json = JsonSerializer.Serialize(
            new { status = (int)status, errors = reasons.Select(reason => new { name, reason }) });
        using var request = new HttpRequestMessage(HttpMethod.Put, "https://api.example.com/test");
        using var response = new HttpResponseMessage(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/problem+json"),
        };

        return await ApiException.Create(request, HttpMethod.Put, response, new RefitSettings());
    }

    private StubApiResponse<T> Own<T>(StubApiResponse<T> response)
        where T : class
    {
        _owned.Add(response);
        return response;
    }

    public void Dispose()
    {
        foreach (var owned in _owned)
        {
            owned.Dispose();
        }
    }
}