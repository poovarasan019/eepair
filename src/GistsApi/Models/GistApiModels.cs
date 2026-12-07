namespace GistsApi.Models;

/// <summary>
/// API response envelope for a user's public gists.
/// </summary>
public sealed record UserGistsResponse(
    string User,
    int Page,
    int PerPage,
    int Count,
    IReadOnlyList<GistSummary> Gists);

/// <summary>
/// Summary of a single public GitHub Gist.
/// </summary>
public sealed record GistSummary(
    string Id,
    string? Description,
    string HtmlUrl,
    bool Public,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<GistFileSummary> Files);

/// <summary>
/// Summary of a file contained within a GitHub Gist.
/// </summary>
public sealed record GistFileSummary(
    string Filename,
    string? Language,
    long Size,
    string RawUrl);

/// <summary>
/// Consistent error payload returned by the API.
/// </summary>
public sealed record ApiErrorResponse(
    string Error,
    int Status,
    string? Detail = null);
