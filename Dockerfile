# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached until a project file changes.
COPY common.props ./
COPY src/Sinyalio.Domain.Shared/Sinyalio.Domain.Shared.csproj src/Sinyalio.Domain.Shared/
COPY src/Sinyalio.Domain/Sinyalio.Domain.csproj src/Sinyalio.Domain/
COPY src/Sinyalio.Application.Contracts/Sinyalio.Application.Contracts.csproj src/Sinyalio.Application.Contracts/
COPY src/Sinyalio.Application/Sinyalio.Application.csproj src/Sinyalio.Application/
COPY src/Sinyalio.EntityFrameworkCore/Sinyalio.EntityFrameworkCore.csproj src/Sinyalio.EntityFrameworkCore/
COPY src/Sinyalio.HttpApi/Sinyalio.HttpApi.csproj src/Sinyalio.HttpApi/
COPY host/Sinyalio.HttpApi.Host/Sinyalio.HttpApi.Host.csproj host/Sinyalio.HttpApi.Host/
RUN dotnet restore host/Sinyalio.HttpApi.Host/Sinyalio.HttpApi.Host.csproj

COPY . .
RUN dotnet publish host/Sinyalio.HttpApi.Host/Sinyalio.HttpApi.Host.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Mount points for report photos and data-protection keys; a fresh named volume takes over this ownership.
RUN mkdir -p /app/data/blobs /app/data/keys && chown -R "$APP_UID" /app/data
# The image's built-in unprivileged user; it writes only to the mounted blob and data-protection directories.
USER $APP_UID
ENTRYPOINT ["dotnet", "Sinyalio.HttpApi.Host.dll"]
