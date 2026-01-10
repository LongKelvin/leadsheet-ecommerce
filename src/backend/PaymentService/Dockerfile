# PaymentService/Dockerfile
# Use .NET 10 preview SDK for building
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src/backend

# Copy project files for dependency resolution
COPY ["PaymentService/PaymentService.Api/PaymentService.Api.csproj", "PaymentService/PaymentService.Api/"]
COPY ["PaymentService/PaymentService.Infrastructure/PaymentService.Infrastructure.csproj", "PaymentService/PaymentService.Infrastructure/"]
COPY ["PaymentService/PaymentService.Application/PaymentService.Application.csproj", "PaymentService/PaymentService.Application/"]
COPY ["PaymentService/PaymentService.Domain/PaymentService.Domain.csproj", "PaymentService/PaymentService.Domain/"]
COPY ["Shared/Shared.Common/Shared.Common.csproj", "Shared/Shared.Common/"]
COPY ["Shared/Shared.Infrastructure/Shared.Infrastructure.csproj", "Shared/Shared.Infrastructure/"]

# Restore dependencies
RUN dotnet restore "PaymentService/PaymentService.Api/PaymentService.Api.csproj"

# Copy all source files
COPY ["PaymentService/", "PaymentService/"]
COPY ["Shared/Shared.Common/", "Shared/Shared.Common/"]
COPY ["Shared/Shared.Infrastructure/", "Shared/Shared.Infrastructure/"]

# Build the application
RUN dotnet build "PaymentService/PaymentService.Api/PaymentService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "PaymentService/PaymentService.Api/PaymentService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 10 preview runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final

WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "PaymentService.Api.dll"]
