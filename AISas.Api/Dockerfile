# Build from the repository root so seed.sql is included:
#   docker build -f AISas.Api/Dockerfile -t aisas-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY AISas.Api/AISas.Api.csproj AISas.Api/
RUN dotnet restore AISas.Api/AISas.Api.csproj
COPY seed.sql .
COPY AISas.Api/ AISas.Api/
RUN dotnet publish AISas.Api/AISas.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# The hosting provider gives the port in PORT (Render uses 10000); TLS is terminated by its proxy.
ENV ASPNETCORE_HTTP_PORTS=10000 \
    DisableHttpsRedirection=true \
    Database__MigrateOnStartup=true
EXPOSE 10000
ENTRYPOINT ["dotnet", "AISas.Api.dll"]
