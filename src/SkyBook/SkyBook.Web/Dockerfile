# Build context is the repository root (see docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Shared/BaggageRecovery.Contracts/BaggageRecovery.Contracts.csproj src/Shared/BaggageRecovery.Contracts/
COPY src/Shared/BaggageRecovery.Messaging/BaggageRecovery.Messaging.csproj src/Shared/BaggageRecovery.Messaging/
COPY src/SkyBook/SkyBook.Web/SkyBook.Web.csproj src/SkyBook/SkyBook.Web/
RUN dotnet restore src/SkyBook/SkyBook.Web/SkyBook.Web.csproj
COPY src/ src/
RUN dotnet publish src/SkyBook/SkyBook.Web/SkyBook.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# SH-12: mount point for the data-protection keys volume (see docker-compose.yml).
RUN mkdir -p /keys
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SkyBook.Web.dll"]
