# LeadService/Dockerfile

# Use .NET 9 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src/backend

# Copy project files for dependency resolution
COPY ["LeadService/LeadService.Api/LeadService.Api.csproj", "LeadService/LeadService.Api/"]
COPY ["LeadService/LeadService.Infrastructure/LeadService.Infrastructure.csproj", "LeadService/LeadService.Infrastructure/"]
COPY ["LeadService/LeadService.Application/LeadService.Application.csproj", "LeadService/LeadService.Application/"]
COPY ["LeadService/LeadService.Domain/LeadService.Domain.csproj", "LeadService/LeadService.Domain/"]
COPY ["Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "Shared/Shared.Infrastructure/"]
COPY ["Shared/Shared.Common/Shared.Common.csproj", "Shared/Shared.Common/"]

# Restore dependencies
RUN dotnet restore "LeadService/LeadService.Api/LeadService.Api.csproj"

# Copy all source files
COPY ["LeadService/", "LeadService/"]
COPY ["Shared/", "Shared/"]

# Build the application
RUN dotnet build "LeadService/LeadService.Api/LeadService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "LeadService/LeadService.Api/LeadService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 9 runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app
COPY --from=publish /app/publish .

EXPOSE 80

ENTRYPOINT ["dotnet", "LeadService.Api.dll"]
