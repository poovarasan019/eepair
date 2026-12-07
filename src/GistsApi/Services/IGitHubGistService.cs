using GistsApi.Models;

namespace GistsApi.Services;

/// <summary>
/// Outcome of fetching public gists for a GitHub user.
/// </summary>
public enum GitHubGistResultStatus
{
    Success,
    UserNotFound,
    RateLimited,
    Timeout,
    UpstreamError
}

/// <summary>
/// Explicit result wrapper for GitHub Gist lookups.
/// </summary>
public sealed record GitHubGistResult(
    GitHubGistResultStatus Status,
    IReadOnlyList<GistSummary>? Gists = null,
    string? ErrorMessage = null,
    int? RetryAfterSeconds = null)
{
    public static GitHubGistResult Ok(IReadOnlyList<GistSummary> gists) =>
        new(GitHubGistResultStatus.Success, Gists: gists);

    public static GitHubGistResult NotFound(string message) =>
        new(GitHubGistResultStatus.UserNotFound, ErrorMessage: message);

    public static GitHubGistResult RateLimited(string message, int? retryAfterSeconds = null) =>
        new(GitHubGistResultStatus.RateLimited, ErrorMessage: message, RetryAfterSeconds: retryAfterSeconds);

    public static GitHubGistResult Timeout(string message) =>
        new(GitHubGistResultStatus.Timeout, ErrorMessage: message);

    public static GitHubGistResult UpstreamError(string message) =>
        new(GitHubGistResultStatus.UpstreamError, ErrorMessage: message);
}

/// <summary>
/// Boundary service for retrieving public Gists from the GitHub REST API.
/// </summary>
public interface IGitHubGistService
{
    Task<GitHubGistResult> GetUserPublicGistsAsync(
        string username,
        int page,
        int perPage,
        CancellationToken cancellationToken = default);
}
