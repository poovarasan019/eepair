# GitHub Gists API

An ASP.NET Core (.NET 10) HTTP API that fetches and returns a GitHub user's public Gists on `/<USER>`, packaged in a container listening on port `8080`.

## Architecture

- **Controllers**:
  - `GET /{user}` (`GistsController`) — validates the GitHub username and pagination query parameters (`page`, `per_page`), delegates to `IGitHubGistService`, and returns a structured JSON response or mapped error payload.
  - `GET /health` (`HealthController`) — lightweight health check (`200 OK`, `{"status":"ok"}`).
- **GitHub Boundary** (`GitHubGistService`):
  - Uses a typed `HttpClient` calling `GET /users/{username}/gists` (1 upstream call per request to conserve rate limits).
  - Distinguishes a non-existent user (`404 Not Found`) from an existing user with zero public gists (`200 OK` with `"count": 0, "gists": []`).
  - Filters to `public == true` and projects each gist to a clean response contract.
  - Maps upstream failures cleanly: `404` -> `404`, `403`/`429` -> `503` (forwarding `Retry-After` when available), `5xx`/network errors -> `502`, timeouts -> `504`.

## Configuration

| Environment Variable | Default | Description |
| --- | --- | --- |
| `GITHUB_API_BASE_URL` | `https://api.github.com` | Base URL for the GitHub REST API |
| `GITHUB_TOKEN` | *(unset)* | Optional personal access token for higher rate limits |
| `GITHUB_TIMEOUT_SECONDS` | `10` | Upstream HTTP request timeout in seconds |

## Running Locally (Dev Container)

This repository includes `.devcontainer/devcontainer.json` configured with the `.NET 10` SDK (`mcr.microsoft.com/devcontainers/dotnet:10.0`).

1. Open the repository in VS Code (or a compatible Dev Container client) and run **Dev Containers: Reopen in Container**.
2. Run the automated tests:
   ```bash
   dotnet test
   ```
3. Run the API locally on port `8080`:
   ```bash
   ASPNETCORE_URLS=http://+:8080 dotnet run --project src/GistsApi
   ```
4. Query the API:
   ```bash
   curl http://localhost:8080/octocat
   curl "http://localhost:8080/octocat?page=1&per_page=5"
   curl http://localhost:8080/health
   ```

## Running with Docker / Podman

Build the container image:
```bash
docker build -t gists-api .
```

Run the container on port `8080`:
```bash
docker run --rm -p 8080:8080 gists-api
```

Optionally pass a GitHub token to increase rate limits:
```bash
docker run --rm -p 8080:8080 -e GITHUB_TOKEN=<your_token> gists-api
```

## Example Response (`GET /octocat?per_page=1`)

```json
{
  "user": "octocat",
  "page": 1,
  "perPage": 1,
  "count": 1,
  "gists": [
    {
      "id": "aa5a315d61ae9438b18d",
      "description": "Hello World Examples",
      "htmlUrl": "https://gist.github.com/octocat/aa5a315d61ae9438b18d",
      "public": true,
      "createdAt": "2010-04-14T02:15:15+00:00",
      "updatedAt": "2011-06-20T11:34:15+00:00",
      "files": [
        {
          "filename": "hello_world.rb",
          "language": "Ruby",
          "size": 167,
          "rawUrl": "https://gist.githubusercontent.com/octocat/aa5a315d61ae9438b18d/raw/hello_world.rb"
        }
      ]
    }
  ]
}
```
