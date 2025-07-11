# FileStorageService.Api/Dockerfile

# Use .NET 9 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files
COPY ["FileStorageService.Api/FileStorageService.Api.csproj", "FileStorageService.Api/"]
COPY ["FileStorageService.Infrastructure/FileStorageService.Infrastructure.csproj", "FileStorageService.Infrastructure/"]
COPY ["FileStorageService.Application/FileStorageService.Application.csproj", "FileStorageService.Application/"]
COPY ["FileStorageService.Domain/FileStorageService.Domain.csproj", "FileStorageService.Domain/"]

# Restore dependencies
WORKDIR "/src/FileStorageService.Api"
RUN dotnet restore "FileStorageService.Api.csproj"

# Copy all files
WORKDIR "/src"
COPY ["FileStorageService.Api", "FileStorageService.Api/"]
COPY ["FileStorageService.Infrastructure", "FileStorageService.Infrastructure/"]
COPY ["FileStorageService.Application", "FileStorageService.Application/"]
COPY ["FileStorageService.Domain", "FileStorageService.Domain/"]

# Build the application
WORKDIR "/src/FileStorageService.Api"
RUN dotnet build "FileStorageService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "FileStorageService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 9 runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app
COPY --from=publish /app/publish .

EXPOSE 80

ENTRYPOINT ["dotnet", "FileStorageService.Api.dll"]
