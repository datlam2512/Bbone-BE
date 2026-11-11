FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props Bbone.sln ./
COPY src/ src/
COPY tests/ tests/
RUN dotnet restore src/Bbone.Api/Bbone.Api.csproj
RUN dotnet publish src/Bbone.Api/Bbone.Api.csproj -c Release --no-restore -o /app /p:UseAppHost=false
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
RUN mkdir -p /keys /app/.data/keys /app/.data/public-media \
    && chown -R "$APP_UID":"$APP_UID" /keys /app/.data
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet","Bbone.Api.dll"]
