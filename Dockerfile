# Use SDK image to build and publish
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copy solution and project files
COPY RestaurantBotPOC.sln ./
COPY src/RestaurantBotPOC.Domain/RestaurantBotPOC.Domain.csproj src/RestaurantBotPOC.Domain/
COPY src/RestaurantBotPOC.Contracts/RestaurantBotPOC.Contracts.csproj src/RestaurantBotPOC.Contracts/
COPY src/RestaurantBotPOC.Application/RestaurantBotPOC.Application.csproj src/RestaurantBotPOC.Application/
COPY src/RestaurantBotPOC.Infrastructure/RestaurantBotPOC.Infrastructure.csproj src/RestaurantBotPOC.Infrastructure/
COPY src/RestaurantBotPOC.Persistence/RestaurantBotPOC.Persistence.csproj src/RestaurantBotPOC.Persistence/
COPY src/RestaurantBotPOC.Platform.Core/RestaurantBotPOC.Platform.Core.csproj src/RestaurantBotPOC.Platform.Core/
COPY src/RestaurantBotPOC.Api/RestaurantBotPOC.Api.csproj src/RestaurantBotPOC.Api/

# Restore dependencies
RUN dotnet restore

# Copy all source files and compile
COPY src/ src/
RUN dotnet build -c Release -o /app/build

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
