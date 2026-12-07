namespace GistsApi.Configuration;

/// <summary>
/// Configuration settings for the GitHub REST API client.
/// </summary>
public sealed class GitHubOptions
{
    public const string SectionName = "GitHub";

    public string BaseUrl { get; set; } = "https://api.github.com";

    public string? Token { get; set; }

    public int TimeoutSeconds { get; set; } = 10;

    public string ApiVersion { get; set; } = "2022-11-28";

    public string UserAgent { get; set; } = "GistsApi/1.0";
}
