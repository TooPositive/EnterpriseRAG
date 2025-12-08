# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files
COPY EnterpriseRAG.sln ./
COPY EnterpriseRAG.Core/EnterpriseRAG.Core.csproj EnterpriseRAG.Core/
COPY EnterpriseRAG.AI/EnterpriseRAG.AI.csproj EnterpriseRAG.AI/
COPY EnterpriseRAG.Infrastructure/EnterpriseRAG.Infrastructure.csproj EnterpriseRAG.Infrastructure/
COPY EnterpriseRAG.Api/EnterpriseRAG.Api.csproj EnterpriseRAG.Api/

# Restore dependencies
RUN dotnet restore EnterpriseRAG.Api/EnterpriseRAG.Api.csproj

# Copy all source code
COPY . .

# Build and publish
RUN dotnet publish EnterpriseRAG.Api/EnterpriseRAG.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Create non-root user for security
RUN adduser --disabled-password --gecos '' appuser
USER appuser

COPY --from=build /app/publish .

# Expose port
EXPOSE 8080

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=5s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

ENTRYPOINT ["dotnet", "EnterpriseRAG.Api.dll"]
