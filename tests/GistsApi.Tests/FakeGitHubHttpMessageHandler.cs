namespace GistsApi.Tests;

/// <summary>
/// Deterministic HTTP handler used to mock the GitHub REST API boundary in tests.
/// </summary>
public sealed class FakeGitHubHttpMessageHandler(
    Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(responder(request));
    }
}
