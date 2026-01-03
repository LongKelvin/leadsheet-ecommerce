# UserService.Api/Dockerfile
# Use .NET 9 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src/backend

# Copy project files for dependency resolution
COPY ["UserService/UserService.Api/UserService.Api.csproj", "UserService/UserService.Api/"]
COPY ["UserService/UserService.Infrastructure/UserService.Infrastructure.csproj", "UserService/UserService.Infrastructure/"]
COPY ["UserService/UserService.Application/UserService.Application.csproj", "UserService/UserService.Application/"]
COPY ["UserService/UserService.Domain/UserService.Domain.csproj", "UserService/UserService.Domain/"]
COPY ["UserService/UserService.Contracts/UserService.Contracts.csproj", "UserService/UserService.Contracts/"]
COPY ["Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "Shared/Shared.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "UserService/UserService.Api/UserService.Api.csproj"

# Copy all source files
COPY ["UserService/", "UserService/"]
COPY ["Shared/Shared.Infrastructure/", "Shared/Shared.Infrastructure/"]

# Build the application
RUN dotnet build "UserService/UserService.Api/UserService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "UserService/UserService.Api/UserService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 9 runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app
COPY --from=publish /app/publish .
# Create empty secrets.json to satisfy old Program.cs configuration loading
RUN echo '{}' > secrets.json
EXPOSE 80
ENTRYPOINT ["dotnet", "UserService.Api.dll"]