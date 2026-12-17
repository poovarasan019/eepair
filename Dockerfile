# syntax=docker/dockerfile:1

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
ARG TARGETARCH
WORKDIR /src

# Restore dependencies first so this layer is cached unless the project file changes.
COPY src/GistsApi/GistsApi.csproj src/GistsApi/
RUN dotnet restore src/GistsApi/GistsApi.csproj ${TARGETARCH:+-a "$TARGETARCH"}

# Copy source and publish a minimal framework-dependent release build.
COPY . .
RUN dotnet build src/GistsApi/GistsApi.csproj
RUN dotnet publish src/GistsApi/GistsApi.csproj \
        -c Release \
        ${TARGETARCH:+-a "$TARGETARCH"} \
        -o /app/publish \
        -p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID
ENTRYPOINT ["dotnet", "GistsApi.dll"]
