using System.Text.Json.Serialization;

namespace GistsApi.Models;

/// <summary>
/// Upstream representation of a GitHub Gist from GET /users/{username}/gists.
/// </summary>
public sealed class GitHubGistDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("html_url")]
    public string HtmlUrl { get; set; } = string.Empty;

    [JsonPropertyName("public")]
    public bool Public { get; set; }

    [JsonPropertyName("created_at")]
    public DateTimeOffset CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; }

    [JsonPropertyName("files")]
    public Dictionary<string, GitHubGistFileDto> Files { get; set; } = new();
}

/// <summary>
/// Upstream representation of a file entry inside a GitHub Gist.
/// </summary>
public sealed class GitHubGistFileDto
{
    [JsonPropertyName("filename")]
    public string Filename { get; set; } = string.Empty;

    [JsonPropertyName("language")]
    public string? Language { get; set; }

    [JsonPropertyName("size")]
    public long Size { get; set; }

    [JsonPropertyName("raw_url")]
    public string RawUrl { get; set; } = string.Empty;
}
