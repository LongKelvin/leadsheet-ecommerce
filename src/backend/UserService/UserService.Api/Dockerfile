# UserService.Api/Dockerfile
# Use .NET 9 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["UserService.Api/UserService.Api.csproj", "UserService.Api/"]
COPY ["UserService.Infrastructure/UserService.Infrastructure.csproj", "UserService.Infrastructure/"]
COPY ["UserService.Application/UserService.Application.csproj", "UserService.Application/"]
COPY ["UserService.Domain/UserService.Domain.csproj", "UserService.Domain/"]
COPY ["UserService.Contracts/UserService.Contracts.csproj", "UserService.Contracts/"]

# Restore dependencies
WORKDIR "/src/UserService.Api"
RUN dotnet restore "UserService.Api.csproj"
WORKDIR "/src"
COPY ["UserService.Api", "UserService.Api/"]
COPY ["UserService.Infrastructure", "UserService.Infrastructure/"]
COPY ["UserService.Application", "UserService.Application/"]
COPY ["UserService.Domain", "UserService.Domain/"]
COPY ["UserService.Contracts", "UserService.Contracts/"]

# Build the application
WORKDIR "/src/UserService.Api"
RUN dotnet build "UserService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "UserService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 9 runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "UserService.Api.dll"]