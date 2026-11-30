# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Stjaerspil.Portal.Domain/*.csproj src/Stjaerspil.Portal.Domain/
COPY src/Stjaerspil.Portal.Application/*.csproj src/Stjaerspil.Portal.Application/
COPY src/Stjaerspil.Portal.Infrastructure/*.csproj src/Stjaerspil.Portal.Infrastructure/
COPY src/Stjaerspil.Portal.Web/*.csproj src/Stjaerspil.Portal.Web/
RUN dotnet restore src/Stjaerspil.Portal.Web/Stjaerspil.Portal.Web.csproj
COPY src/ src/
RUN dotnet publish src/Stjaerspil.Portal.Web/Stjaerspil.Portal.Web.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# curl bruges af Coolifys healthcheck.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
    CMD curl -fsS http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "Stjaerspil.Portal.Web.dll"]
