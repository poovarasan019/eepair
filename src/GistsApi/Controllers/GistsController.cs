using System.Text.RegularExpressions;
using GistsApi.Models;
using GistsApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GistsApi.Controllers;

/// <summary>
/// Exposes public GitHub Gists for a requested username.
/// </summary>
[ApiController]
public sealed partial class GistsController(
    IGitHubGistService gistService,
    ILogger<GistsController> logger) : ControllerBase
{
    private const int DefaultPage = 1;
    private const int DefaultPerPage = 30;
    private const int MaxPerPage = 100;

    /// <summary>
    /// Returns public Gists for the given GitHub user.
    /// </summary>
    [HttpGet("/{user}")]
    [ProducesResponseType<UserGistsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType<ApiErrorResponse>(StatusCodes.Status504GatewayTimeout)]
    public async Task<IActionResult> GetUserGists(
        string user,
        [FromQuery] int page = DefaultPage,
        [FromQuery(Name = "per_page")] int perPage = DefaultPerPage,
        CancellationToken cancellationToken = default)
    {
        logger.LogDebug("Handling GET /{User} (page={Page}, per_page={PerPage}).", user, page, perPage);

        if (!GitHubUsernameRegex().IsMatch(user))
        {
            logger.LogDebug("Rejected invalid GitHub username {User}.", user);
            return BadRequest(new ApiErrorResponse(
                "Invalid GitHub username.",
                StatusCodes.Status400BadRequest,
                "Username must be 1-39 alphanumeric characters or single hyphens, and cannot start or end with a hyphen."));
        }

        if (page < 1)
        {
            logger.LogDebug("Rejected invalid page={Page} for user {User}.", page, user);
            return BadRequest(new ApiErrorResponse(
                "Invalid pagination parameter.",
                StatusCodes.Status400BadRequest,
                "'page' must be greater than or equal to 1."));
        }

        if (perPage is < 1 or > MaxPerPage)
        {
            logger.LogDebug("Rejected invalid per_page={PerPage} for user {User}.", perPage, user);
            return BadRequest(new ApiErrorResponse(
                "Invalid pagination parameter.",
                StatusCodes.Status400BadRequest,
                $"'per_page' must be between 1 and {MaxPerPage}."));
        }

        var result = await gistService.GetUserPublicGistsAsync(user, page, perPage, cancellationToken);

        return result.Status switch
        {
            GitHubGistResultStatus.Success => Ok(new UserGistsResponse(
                user,
                page,
                perPage,
                result.Gists!.Count,
                result.Gists)),

            GitHubGistResultStatus.UserNotFound => NotFound(new ApiErrorResponse(
                "User not found.",
                StatusCodes.Status404NotFound,
                result.ErrorMessage)),

            GitHubGistResultStatus.RateLimited => RateLimitedResult(result),

            GitHubGistResultStatus.Timeout => StatusCode(
                StatusCodes.Status504GatewayTimeout,
                new ApiErrorResponse(
                    "Upstream timeout.",
                    StatusCodes.Status504GatewayTimeout,
                    result.ErrorMessage)),

            _ => StatusCode(
                StatusCodes.Status502BadGateway,
                new ApiErrorResponse(
                    "Upstream GitHub error.",
                    StatusCodes.Status502BadGateway,
                    result.ErrorMessage))
        };
    }

    private IActionResult RateLimitedResult(GitHubGistResult result)
    {
        if (result.RetryAfterSeconds is { } retryAfter)
        {
            Response.Headers.RetryAfter = retryAfter.ToString();
        }

        return StatusCode(
            StatusCodes.Status503ServiceUnavailable,
            new ApiErrorResponse(
                "Upstream rate limit exceeded.",
                StatusCodes.Status503ServiceUnavailable,
                result.ErrorMessage));
    }

    [GeneratedRegex(@"^[a-zA-Z0-9](?:[a-zA-Z0-9]|-(?=[a-zA-Z0-9])){0,38}$")]
    private static partial Regex GitHubUsernameRegex();
}
