# Use SDK image to build and publish
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy project files. Deliberately not the .sln or Tests/ - dotnet restore/build below target the
# Api project directly, so only its dependency graph needs to be present (the .sln also lists the
# xUnit test project, which the production image has no reason to build).
COPY src/RestaurantBotPOC.Contracts/RestaurantBotPOC.Contracts.csproj src/RestaurantBotPOC.Contracts/
COPY src/Modules.Restaurant.Contracts/Modules.Restaurant.Contracts.csproj src/Modules.Restaurant.Contracts/
COPY src/RestaurantBotPOC.Platform.Core/RestaurantBotPOC.Platform.Core.csproj src/RestaurantBotPOC.Platform.Core/
COPY src/Modules.Restaurant.Domain/Modules.Restaurant.Domain.csproj src/Modules.Restaurant.Domain/
COPY src/Platform.Application/Platform.Application.csproj src/Platform.Application/
COPY src/Modules.Restaurant.Application/Modules.Restaurant.Application.csproj src/Modules.Restaurant.Application/
COPY src/Platform.Infrastructure/Platform.Infrastructure.csproj src/Platform.Infrastructure/
COPY src/Platform.Api/Platform.Api.csproj src/Platform.Api/
COPY src/RestaurantBotPOC.Persistence/RestaurantBotPOC.Persistence.csproj src/RestaurantBotPOC.Persistence/
COPY src/Modules.Restaurant.Api/Modules.Restaurant.Api.csproj src/Modules.Restaurant.Api/
COPY src/RestaurantBotPOC.Api/RestaurantBotPOC.Api.csproj src/RestaurantBotPOC.Api/

# Restore dependencies
RUN dotnet restore src/RestaurantBotPOC.Api/RestaurantBotPOC.Api.csproj

# Copy all source files and compile
COPY src/ src/
RUN dotnet build src/RestaurantBotPOC.Api/RestaurantBotPOC.Api.csproj -c Release -o /app/build

# Publish the application
FROM build AS publish
RUN dotnet publish src/RestaurantBotPOC.Api/RestaurantBotPOC.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Use runtime image for hosting
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Expose ASP.NET Core default port for .NET 8.0 (8080)
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "RestaurantBotPOC.Api.dll"]
