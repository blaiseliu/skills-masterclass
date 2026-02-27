# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files
COPY RealEstateMultiAgent.sln ./
COPY src/RealEstateAgents.Core/RealEstateAgents.Core.csproj ./src/RealEstateAgents.Core/
COPY src/RealEstateAgents.Tools/RealEstateAgents.Tools.csproj ./src/RealEstateAgents.Tools/
COPY src/RealEstateAgents.Memory/RealEstateAgents.Memory.csproj ./src/RealEstateAgents.Memory/
COPY src/RealEstateAgents.Compliance/RealEstateAgents.Compliance.csproj ./src/RealEstateAgents.Compliance/
COPY src/RealEstateAgents.Api/RealEstateAgents.Api.csproj ./src/RealEstateAgents.Api/
COPY src/RealEstateAgents.Worker/RealEstateAgents.Worker.csproj ./src/RealEstateAgents.Worker/
COPY tests/RealEstateAgents.UnitTests/RealEstateAgents.UnitTests.csproj ./tests/RealEstateAgents.UnitTests/
COPY tests/RealEstateAgents.IntegrationTests/RealEstateAgents.IntegrationTests.csproj ./tests/RealEstateAgents.IntegrationTests/

# Restore dependencies
RUN dotnet restore

# Copy source code
COPY . .

# Build the application
WORKDIR /src/src/RealEstateAgents.Api
RUN dotnet build -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Final stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Create non-root user for security
RUN adduser --disabled-password --gecos '' appuser

# Copy published application
COPY --from=publish /app/publish .

# Copy supporting files
COPY prompts/ ./prompts/
COPY knowledge/ ./knowledge/

# Set ownership
RUN chown -R appuser:appuser /app

# Switch to non-root user
USER appuser

# Expose ports
EXPOSE 8080
EXPOSE 8081

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Entry point
ENTRYPOINT ["dotnet", "RealEstateAgents.Api.dll"]
