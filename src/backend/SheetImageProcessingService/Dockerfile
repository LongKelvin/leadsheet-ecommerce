# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy project files
COPY ["SheetImageProcessingService/SheetImageProcessingService.Host/SheetImageProcessingService.Host.csproj", "SheetImageProcessingService/SheetImageProcessingService.Host/"]
COPY ["SheetImageProcessingService/SheetImageProcessingService.Infrastructure/SheetImageProcessingService.Infrastructure.csproj", "SheetImageProcessingService/SheetImageProcessingService.Infrastructure/"]
COPY ["SheetImageProcessingService/SheetImageProcessingService.Application/SheetImageProcessingService.Application.csproj", "SheetImageProcessingService/SheetImageProcessingService.Application/"]
COPY ["SheetImageProcessingService/SheetImageProcessingService.Domain/SheetImageProcessingService.Domain.csproj", "SheetImageProcessingService/SheetImageProcessingService.Domain/"]
COPY ["Shared/Shared.Storage/Shared.Storage.csproj", "Shared/Shared.Storage/"]

# Restore dependencies
RUN dotnet restore "SheetImageProcessingService/SheetImageProcessingService.Host/SheetImageProcessingService.Host.csproj"

# Copy all source code
COPY ["SheetImageProcessingService/", "SheetImageProcessingService/"]
COPY ["Shared/Shared.Storage/", "Shared/Shared.Storage/"]

# Build application
WORKDIR "/src/SheetImageProcessingService/SheetImageProcessingService.Host"
RUN dotnet build "SheetImageProcessingService.Host.csproj" -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish "SheetImageProcessingService.Host.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Install required system fonts for ImageSharp
RUN apt-get update && apt-get install -y --no-install-recommends \
    fontconfig \
    fonts-liberation \
    && rm -rf /var/lib/apt/lists/*

# Create non-root user
RUN useradd -m -u 1000 appuser && chown -R appuser:appuser /app
USER appuser

# Copy published app
COPY --from=publish /app/publish .

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
    CMD dotnet SheetImageProcessingService.Host.dll --health || exit 1

# Set environment
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true

ENTRYPOINT ["dotnet", "SheetImageProcessingService.Host.dll"]
