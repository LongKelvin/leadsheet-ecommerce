# UserService.Api/Dockerfile
# Use .NET 10 preview SDK for building
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src
COPY ["UserService.Api/UserService.Api.csproj", "UserService.Api/"]
COPY ["UserService.Infrastructure/UserService.Infrastructure.csproj", "UserService.Infrastructure/"]
COPY ["UserService.Application/UserService.Application.csproj", "UserService.Application/"]
COPY ["UserService.Domain/UserService.Domain.csproj", "UserService.Domain/"]
WORKDIR "/src/UserService.Api"
RUN dotnet restore "UserService.Api.csproj"
WORKDIR "/src"
COPY ["UserService.Api", "UserService.Api/"]
COPY ["UserService.Infrastructure", "UserService.Infrastructure/"]
COPY ["UserService.Application", "UserService.Application/"]
COPY ["UserService.Domain", "UserService.Domain/"]
WORKDIR "/src/UserService.Api"
RUN dotnet build "UserService.Api.csproj" -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish "UserService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Use .NET 10 preview runtime for the final image
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS final
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "UserService.Api.dll"]