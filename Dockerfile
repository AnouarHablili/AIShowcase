# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first for layer caching
COPY *.sln ./
COPY src/AIShowcase.Core/AIShowcase.Core.csproj src/AIShowcase.Core/
COPY src/AIShowcase.Shared/AIShowcase.Shared.csproj src/AIShowcase.Shared/
COPY src/AIShowcase.Mcp/AIShowcase.Mcp.csproj src/AIShowcase.Mcp/
COPY src/AIShowcase.Web/AIShowcase.Web.csproj src/AIShowcase.Web/

# Restore dependencies (fresh restore in container)
RUN dotnet restore src/AIShowcase.Web/AIShowcase.Web.csproj

# Copy the rest of the source code (excluding obj/bin via .dockerignore)
COPY src/AIShowcase.Core/ src/AIShowcase.Core/
COPY src/AIShowcase.Shared/ src/AIShowcase.Shared/
COPY src/AIShowcase.Mcp/ src/AIShowcase.Mcp/
COPY src/AIShowcase.Web/ src/AIShowcase.Web/

# Build and publish the application (with restore to ensure clean build)
WORKDIR /src/src/AIShowcase.Web
RUN dotnet publish -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Copy published application
COPY --from=build /app/publish .

# Set environment variables
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DOTNET_RUNNING_IN_CONTAINER=true

# Expose port
EXPOSE 8080

# Use the built-in non-root user (available in .NET 8+ images)
#USER $APP_UID

# Entry point
ENTRYPOINT ["dotnet", "AIShowcase.Web.dll"]
