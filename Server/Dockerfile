FROM mcr.microsoft.com/dotnet/sdk:10.0 AS gradnja
WORKDIR /izvor
COPY Server.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish -c Release -o /izlaz

FROM mcr.microsoft.com/dotnet/aspnet:10.0
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=gradnja /izlaz .
RUN mkdir /data && chown $APP_UID /data
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8787 BRONXAMP_PODACI=/data BRONXAMP_IZA_PROXYJA=1
VOLUME /data
HEALTHCHECK --interval=30s --timeout=5s CMD curl -fsS http://127.0.0.1:8787/api/v1/health || exit 1
ENTRYPOINT ["dotnet", "BronxampServer.dll"]
