# Build context is the repository root (see docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Shared/BaggageRecovery.Contracts/BaggageRecovery.Contracts.csproj src/Shared/BaggageRecovery.Contracts/
COPY src/Shared/BaggageRecovery.Messaging/BaggageRecovery.Messaging.csproj src/Shared/BaggageRecovery.Messaging/
COPY src/BagTrace/BagTrace.Web/BagTrace.Web.csproj src/BagTrace/BagTrace.Web/
RUN dotnet restore src/BagTrace/BagTrace.Web/BagTrace.Web.csproj
COPY src/ src/
RUN dotnet publish src/BagTrace/BagTrace.Web/BagTrace.Web.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BagTrace.Web.dll"]
