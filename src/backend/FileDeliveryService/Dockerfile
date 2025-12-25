# FileDeliveryService/Dockerfile
# Use .NET 9 SDK for building
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src/backend

# Copy project files for dependency resolution
COPY ["FileDeliveryService/FileDeliveryService.Api/FileDeliveryService.Api.csproj", "FileDeliveryService/FileDeliveryService.Api/"]
COPY ["FileDeliveryService/FileDeliveryService.Infrastructure/FileDeliveryService.Infrastructure.csproj", "FileDeliveryService/FileDeliveryService.Infrastructure/"]
COPY ["FileDeliveryService/FileDeliveryService.Application/FileDeliveryService.Application.csproj", "FileDeliveryService/FileDeliveryService.Application/"]
COPY ["FileDeliveryService/FileDeliveryService.Domain/FileDeliveryService.Domain.csproj", "FileDeliveryService/FileDeliveryService.Domain/"]
COPY ["Shared/Shared.Common/Shared.Common.csproj", "Shared/Shared.Common/"]
COPY ["Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "Shared/Shared.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "FileDeliveryService/FileDeliveryService.Api/FileDeliveryService.Api.csproj"

# Copy all source files
COPY ["FileDeliveryService/", "FileDeliveryService/"]
COPY ["Shared/Shared.Common/", "Shared/Shared.Common/"]
COPY ["Shared/Shared.Infrastructure/", "Shared/Shared.Infrastructure/"]

# Build the application
RUN dotnet build "FileDeliveryService/FileDeliveryService.Api/FileDeliveryService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "FileDeliveryService/FileDeliveryService.Api/FileDeliveryService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 9 runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final

WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "FileDeliveryService.Api.dll"]
