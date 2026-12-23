using System.Collections.Concurrent;
using System.Net;
using System.Text;

namespace Neba.TestFactory.Infrastructure;

public sealed record RecordedHttpRequest(
    HttpMethod Method, Uri? Uri, IReadOnlyDictionary<string, string> Headers, string? Body);

// Records each request and answers from a script, one entry per request. An unscripted request throws; code under
// test may catch that, so assert Requests.Count too.
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly ConcurrentQueue<Func<CancellationToken, Task<HttpResponseMessage>>> _script = new();
    private readonly ConcurrentQueue<RecordedHttpRequest> _requests = new();

    public IReadOnlyList<RecordedHttpRequest> Requests => [.. _requests];

    public StubHttpMessageHandler Respond(HttpStatusCode statusCode, string? json = null)
    {
        _script.Enqueue(_ =>
        {
            var response = new HttpResponseMessage(statusCode);

            if (json is not null)
            {
                response.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

            return Task.FromResult(response);
        });

        return this;
    }

    public StubHttpMessageHandler Redirect(string location, HttpStatusCode statusCode = HttpStatusCode.Redirect)
    {
        _script.Enqueue(_ =>
        {
            var response = new HttpResponseMessage(statusCode);
            response.Headers.Location = new Uri(location, UriKind.RelativeOrAbsolute);
            return Task.FromResult(response);
        });

        return this;
    }

    // Answers 200 with a body read from the given stream, so a test can break it after the headers.
    public StubHttpMessageHandler RespondWithBody(Func<Stream> body)
    {
        _script.Enqueue(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(body()) }));
        return this;
    }

    public StubHttpMessageHandler Throw(Exception exception)
    {
        _script.Enqueue(_ => Task.FromException<HttpResponseMessage>(exception));
        return this;
    }

    // Waits until the caller gives up.
    public StubHttpMessageHandler Hang()
    {
        _script.Enqueue(async cancellationToken =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("A hung request ended without cancellation.");
        });

        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var headers = request.Headers
            .Concat(request.Content?.Headers.AsEnumerable() ?? [])
            .ToDictionary(header => header.Key, header => string.Join(",", header.Value), StringComparer.OrdinalIgnoreCase);
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

        _requests.Enqueue(new RecordedHttpRequest(request.Method, request.RequestUri, headers, body));

        var response = _script.TryDequeue(out var next)
            ? await next(cancellationToken)
            : throw new InvalidOperationException("No response was scripted for this request.");
        // A real handler sets this, and Refit needs it to describe a failure.
        response.RequestMessage ??= request;

        return response;
    }
}