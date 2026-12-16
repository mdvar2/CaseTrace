# Build stage: restore in locked mode (same lockfiles as CI), then publish.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY api/ api/
RUN dotnet restore api/CaseTrace.Api/CaseTrace.Api.csproj --locked-mode
RUN dotnet publish api/CaseTrace.Api/CaseTrace.Api.csproj -c Release -o /app --no-restore

# Runtime stage: only the ASP.NET runtime and the published app, running as a non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "CaseTrace.Api.dll"]
