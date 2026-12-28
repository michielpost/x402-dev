# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copy only the project files first so NuGet restore stays cached until
# dependencies change.
COPY src/x402dev/Server/x402dev.Server.csproj src/x402dev/Server/
COPY src/x402dev/Client/x402dev.Client.csproj src/x402dev/Client/
COPY src/x402dev/Shared/x402dev.Shared.csproj src/x402dev/Shared/
COPY src/x402dev.Services/x402dev.Services.csproj src/x402dev.Services/
COPY src/x402dev.Database/x402dev.Database.csproj src/x402dev.Database/
RUN dotnet restore src/x402dev/Server/x402dev.Server.csproj

COPY . .
RUN dotnet publish src/x402dev/Server/x402dev.Server.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    ConnectionStrings__DefaultConnection="Data Source=/app/data/x402dev.db"

# The SQLite database lives in /app/data. Mount a persistent volume at this
# path so container updates keep the database.
RUN mkdir -p /app/data /app/seed
VOLUME ["/app/data"]

COPY --from=build /app/publish .
# Seed database used only when /app/data does not contain a database yet.
COPY src/x402dev/Server/App_Data/x402dev.db /app/seed/x402dev.db
COPY --chmod=755 docker-entrypoint.sh /usr/local/bin/docker-entrypoint.sh

EXPOSE 8080
ENTRYPOINT ["/usr/local/bin/docker-entrypoint.sh"]
CMD ["dotnet", "x402dev.Server.dll"]
