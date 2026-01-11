# OrderService/Dockerfile
# Use .NET 10 preview SDK for building
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src/backend

# Copy project files for dependency resolution
COPY ["OrderService/OrderService.Api/OrderService.Api.csproj", "OrderService/OrderService.Api/"]
COPY ["OrderService/OrderService.Infrastructure/OrderService.Infrastructure.csproj", "OrderService/OrderService.Infrastructure/"]
COPY ["OrderService/OrderService.Application/OrderService.Application.csproj", "OrderService/OrderService.Application/"]
COPY ["OrderService/OrderService.Domain/OrderService.Domain.csproj", "OrderService/OrderService.Domain/"]
COPY ["Shared/Shared.Common/Shared.Common.csproj", "Shared/Shared.Common/"]
COPY ["Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "Shared/Shared.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "OrderService/OrderService.Api/OrderService.Api.csproj"

# Copy all source files
COPY ["OrderService/", "OrderService/"]
COPY ["Shared/Shared.Common/", "Shared/Shared.Common/"]
COPY ["Shared/Shared.Infrastructure/", "Shared/Shared.Infrastructure/"]

# Build the application
RUN dotnet build "OrderService/OrderService.Api/OrderService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "OrderService/OrderService.Api/OrderService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 10 preview runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final

WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "OrderService.Api.dll"]
