using System.Net;
using System.Net.Http.Json;
using System.Text;
using GistsApi.Models;
using GistsApi.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace GistsApi.Tests;

public sealed class GistsControllerTests
{
    [Fact]
    public async Task GetUserGists_ReturnsMappedPublicGists_ForOctocat()
    {
        const string githubPayload = """
            [
              {
                "id": "aa5a315d61ae9438b18d",
                "description": "Hello World Examples",
                "html_url": "https://gist.github.com/octocat/aa5a315d61ae9438b18d",
                "public": true,
                "created_at": "2010-04-14T02:15:15Z",
                "updated_at": "2011-06-20T11:34:15Z",
                "files": {
                  "hello_world.rb": {
                    "filename": "hello_world.rb",
                    "language": "Ruby",
                    "size": 167,
                    "raw_url": "https://gist.githubusercontent.com/octocat/aa5a315d61ae9438b18d/raw/hello_world.rb"
                  }
                }
              },
              {
                "id": "secret-gist-id",
                "description": "Should be filtered",
                "html_url": "https://gist.github.com/octocat/secret-gist-id",
                "public": false,
                "created_at": "2010-04-14T02:15:15Z",
                "updated_at": "2011-06-20T11:34:15Z",
                "files": {}
              }
            ]
            """;

        var handler = new FakeGitHubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(githubPayload, Encoding.UTF8, "application/json")
        });

        using var client = CreateClient(handler);

        var response = await client.GetAsync("/octocat");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<UserGistsResponse>();
        Assert.NotNull(body);
        Assert.Equal("octocat", body.User);
        Assert.Equal(1, body.Page);
        Assert.Equal(30, body.PerPage);
        Assert.Equal(1, body.Count);
        Assert.Single(body.Gists);

        var gist = body.Gists[0];
        Assert.Equal("aa5a315d61ae9438b18d", gist.Id);
        Assert.Equal("Hello World Examples", gist.Description);
        Assert.True(gist.Public);
        Assert.Single(gist.Files);
        Assert.Equal("hello_world.rb", gist.Files[0].Filename);
        Assert.Equal("Ruby", gist.Files[0].Language);
        Assert.Equal(167, gist.Files[0].Size);

        var upstreamRequest = Assert.Single(handler.Requests);
        Assert.Equal("https://api.github.com/users/octocat/gists?page=1&per_page=30", upstreamRequest.RequestUri?.ToString());
        Assert.Contains(upstreamRequest.Headers.GetValues("X-GitHub-Api-Version"), v => v == "2022-11-28");
        Assert.NotEmpty(upstreamRequest.Headers.UserAgent);
    }

    [Fact]
    public async Task GetUserGists_ReturnsEmptyList_WhenUserExistsWithZeroGists()
    {
        var handler = new FakeGitHubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("[]", Encoding.UTF8, "application/json")
        });

        using var client = CreateClient(handler);

        var response = await client.GetAsync("/emptyuser");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<UserGistsResponse>();
        Assert.NotNull(body);
        Assert.Equal("emptyuser", body.User);
        Assert.Equal(0, body.Count);
        Assert.Empty(body.Gists);
    }

    [Fact]
    public async Task GetUserGists_Returns404_WhenGitHubUserDoesNotExist()
    {
        var handler = new FakeGitHubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));

        using var client = CreateClient(handler);

        var response = await client.GetAsync("/does-not-exist-user");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(404, error.Status);
        Assert.Equal("User not found.", error.Error);
    }

    [Theory]
    [InlineData("/-invalid")]
    [InlineData("/invalid-")]
    [InlineData("/bad--user")]
    public async Task GetUserGists_Returns400_ForInvalidUsername_WithoutCallingGitHub(string path)
    {
        var handler = new FakeGitHubHttpMessageHandler(_ =>
            throw new InvalidOperationException("GitHub should not be called for invalid usernames."));

        using var client = CreateClient(handler);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [InlineData("/octocat?page=0")]
    [InlineData("/octocat?per_page=0")]
    [InlineData("/octocat?per_page=101")]
    public async Task GetUserGists_Returns400_ForInvalidPagination(string path)
    {
        var handler = new FakeGitHubHttpMessageHandler(_ =>
            throw new InvalidOperationException("GitHub should not be called for invalid pagination."));

        using var client = CreateClient(handler);

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task GetUserGists_ForwardsPaginationParameters()
    {
        var handler = new FakeGitHubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("[]", Encoding.UTF8, "application/json")
        });

        using var client = CreateClient(handler);

        var response = await client.GetAsync("/octocat?page=2&per_page=5");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<UserGistsResponse>();
        Assert.NotNull(body);
        Assert.Equal(2, body.Page);
        Assert.Equal(5, body.PerPage);

        var upstreamRequest = Assert.Single(handler.Requests);
        Assert.Equal("https://api.github.com/users/octocat/gists?page=2&per_page=5", upstreamRequest.RequestUri?.ToString());
    }

    [Fact]
    public async Task GetUserGists_Returns503WithRetryAfter_WhenGitHubRateLimits()
    {
        var handler = new FakeGitHubHttpMessageHandler(_ =>
        {
            var resp = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            resp.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(42));
            return resp;
        });

        using var client = CreateClient(handler);

        var response = await client.GetAsync("/octocat");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("42", response.Headers.RetryAfter?.Delta?.TotalSeconds.ToString());
    }

    [Fact]
    public async Task GetUserGists_Returns502_WhenGitHubReturns500()
    {
        var handler = new FakeGitHubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));

        using var client = CreateClient(handler);

        var response = await client.GetAsync("/octocat");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Fact]
    public async Task GetUserGists_Returns504_WhenGitHubTimesOut()
    {
        var handler = new FakeGitHubHttpMessageHandler(_ =>
            throw new TaskCanceledException("Request timed out."));

        using var client = CreateClient(handler);

        var response = await client.GetAsync("/octocat");

        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
    }

    [Fact]
    public async Task GetHealth_Returns200Ok()
    {
        var handler = new FakeGitHubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var client = CreateClient(handler);

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static HttpClient CreateClient(FakeGitHubHttpMessageHandler handler)
    {
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.AddHttpClient<IGitHubGistService, GitHubGistService>()
                    .ConfigurePrimaryHttpMessageHandler(() => handler);
            });
        });

        return factory.CreateClient();
    }
}
