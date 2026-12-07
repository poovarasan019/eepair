using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GistsApi.Models;

namespace GistsApi.Services;

/// <summary>
/// Typed HttpClient implementation for GitHub's GET /users/{username}/gists endpoint.
/// </summary>
public sealed class GitHubGistService(
    HttpClient httpClient,
    ILogger<GitHubGistService> logger) : IGitHubGistService
{
    public async Task<GitHubGistResult> GetUserPublicGistsAsync(
        string username,
        int page,
        int perPage,
        CancellationToken cancellationToken = default)
    {
        var relativeUri = $"users/{Uri.EscapeDataString(username)}/gists?page={page}&per_page={perPage}";

        try
        {
            logger.LogDebug("Calling GitHub API endpoint {RelativeUri}.", relativeUri);
            using var response = await httpClient.GetAsync(relativeUri, cancellationToken);

            if (response.Headers.TryGetValues("X-RateLimit-Remaining", out var remainingValues))
            {
                logger.LogDebug(
                    "GitHub rate limit remaining: {RateLimitRemaining}.",
                    remainingValues.FirstOrDefault());
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                logger.LogInformation("GitHub user {Username} was not found (404).", username);
                return GitHubGistResult.NotFound($"GitHub user '{username}' was not found.");
            }

            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests)
            {
                var retryAfter = ExtractRetryAfterSeconds(response);
                logger.LogWarning(
                    "GitHub API rate limit or access denial ({StatusCode}) for user {Username}.",
                    (int)response.StatusCode,
                    username);

                return GitHubGistResult.RateLimited(
                    "GitHub API rate limit exceeded. Try again later or configure GITHUB_TOKEN.",
                    retryAfter);
            }

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "GitHub API returned unexpected status {StatusCode} for user {Username}.",
                    (int)response.StatusCode,
                    username);

                return GitHubGistResult.UpstreamError(
                    $"GitHub API returned status {(int)response.StatusCode}.");
            }

            var dtos = await response.Content.ReadFromJsonAsync<List<GitHubGistDto>>(cancellationToken)
                       ?? [];

            var gists = dtos
                .Where(g => g.Public)
                .Select(MapGist)
                .ToList();

            logger.LogInformation(
                "Fetched {Count} public gists for GitHub user {Username} (page {Page}, per_page {PerPage}).",
                gists.Count,
                username,
                page,
                perPage);

            return GitHubGistResult.Ok(gists);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Timed out calling GitHub API for user {Username}.", username);
            return GitHubGistResult.Timeout("Timed out waiting for GitHub API response.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogError(ex, "HTTP error calling GitHub API for user {Username}.", username);
            return GitHubGistResult.UpstreamError("Failed to communicate with the GitHub API.");
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Invalid JSON received from GitHub API for user {Username}.", username);
            return GitHubGistResult.UpstreamError("Received an invalid response from the GitHub API.");
        }
    }

    private static GistSummary MapGist(GitHubGistDto dto)
    {
        var files = dto.Files.Values
            .Select(f => new GistFileSummary(f.Filename, f.Language, f.Size, f.RawUrl))
            .ToList();

        return new GistSummary(
            dto.Id,
            dto.Description,
            dto.HtmlUrl,
            dto.Public,
            dto.CreatedAt,
            dto.UpdatedAt,
            files);
    }

    private static int? ExtractRetryAfterSeconds(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter?.Delta is { } delta)
        {
            return Math.Max(1, (int)Math.Ceiling(delta.TotalSeconds));
        }

        if (response.Headers.TryGetValues("X-RateLimit-Reset", out var values) &&
            long.TryParse(values.FirstOrDefault(), out var resetEpoch))
        {
            var remaining = resetEpoch - DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (remaining > 0)
            {
                return (int)remaining;
            }
        }

        return null;
    }
}
