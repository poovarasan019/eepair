using System.Net.Http.Headers;
using GistsApi.Configuration;
using GistsApi.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOptions<GitHubOptions>()
    .Configure(options =>
    {
        builder.Configuration.GetSection(GitHubOptions.SectionName).Bind(options);

        if (Environment.GetEnvironmentVariable("GITHUB_API_BASE_URL") is { Length: > 0 } baseUrl)
        {
            options.BaseUrl = baseUrl;
        }

        if (Environment.GetEnvironmentVariable("GITHUB_TOKEN") is { Length: > 0 } token)
        {
            options.Token = token;
        }

        if (int.TryParse(Environment.GetEnvironmentVariable("GITHUB_TIMEOUT_SECONDS"), out var timeoutSeconds) &&
            timeoutSeconds > 0)
        {
            options.TimeoutSeconds = timeoutSeconds;
        }
    })
    .Validate(
        options => Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out _) && options.TimeoutSeconds > 0,
        "GitHub:BaseUrl must be a valid absolute URI and GitHub:TimeoutSeconds must be positive.")
    .ValidateOnStart();

builder.Services.AddHttpClient<IGitHubGistService, GitHubGistService>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<GitHubOptions>>().Value;

    var normalizedBaseUrl = options.BaseUrl.EndsWith('/')
        ? options.BaseUrl
        : $"{options.BaseUrl}/";

    client.BaseAddress = new Uri(normalizedBaseUrl);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);
    client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", options.ApiVersion);

    if (!string.IsNullOrWhiteSpace(options.Token))
    {
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", options.Token);
    }
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

var gitHubOptions = app.Services.GetRequiredService<IOptions<GitHubOptions>>().Value;
app.Logger.LogInformation(
    "Starting GistsApi in {Environment} environment (GitHubBaseUrl={BaseUrl}, TimeoutSeconds={TimeoutSeconds}, TokenConfigured={TokenConfigured}).",
    app.Environment.EnvironmentName,
    gitHubOptions.BaseUrl,
    gitHubOptions.TimeoutSeconds,
    !string.IsNullOrWhiteSpace(gitHubOptions.Token));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();

public partial class Program;
