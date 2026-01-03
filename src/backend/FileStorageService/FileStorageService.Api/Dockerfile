# FileStorageService.Api/Dockerfile

# Use .NET 9 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src/backend

# Copy project files for dependency resolution
COPY ["FileStorageService/FileStorageService.Api/FileStorageService.Api.csproj", "FileStorageService/FileStorageService.Api/"]
COPY ["FileStorageService/FileStorageService.Infrastructure/FileStorageService.Infrastructure.csproj", "FileStorageService/FileStorageService.Infrastructure/"]
COPY ["FileStorageService/FileStorageService.Application/FileStorageService.Application.csproj", "FileStorageService/FileStorageService.Application/"]
COPY ["FileStorageService/FileStorageService.Domain/FileStorageService.Domain.csproj", "FileStorageService/FileStorageService.Domain/"]
COPY ["Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "Shared/Shared.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "FileStorageService/FileStorageService.Api/FileStorageService.Api.csproj"

# Copy all source files
COPY ["FileStorageService/", "FileStorageService/"]
COPY ["Shared/Shared.Infrastructure/", "Shared/Shared.Infrastructure/"]

# Build the application
RUN dotnet build "FileStorageService/FileStorageService.Api/FileStorageService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "FileStorageService/FileStorageService.Api/FileStorageService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 9 runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app
COPY --from=publish /app/publish .
# Create empty secrets.json to satisfy configuration loading requirement
RUN echo '{}' > secrets.json

EXPOSE 80

ENTRYPOINT ["dotnet", "FileStorageService.Api.dll"]
