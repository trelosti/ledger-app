FROM mcr.microsoft.com/dotnet/sdk:10.0 AS source
WORKDIR /source
COPY global.json Directory.Build.props Ledger.slnx ./
COPY src/Host/*.csproj src/Host/
COPY src/Modules/Ledger/Domain/*.csproj src/Modules/Ledger/Domain/
COPY src/Modules/Ledger/Application/*.csproj src/Modules/Ledger/Application/
COPY src/Modules/Ledger/Infrastructure/*.csproj src/Modules/Ledger/Infrastructure/
COPY src/Modules/Ledger/Api/*.csproj src/Modules/Ledger/Api/
COPY tests/Ledger.UnitTests/*.csproj tests/Ledger.UnitTests/
COPY tests/Ledger.IntegrationTests/*.csproj tests/Ledger.IntegrationTests/
RUN dotnet restore Ledger.slnx
COPY . .

FROM source AS test
RUN dotnet build Ledger.slnx --no-restore -c Release
ENTRYPOINT ["dotnet", "test", "Ledger.slnx", "--no-build", "-c", "Release", "--logger", "trx", "--results-directory", "/results/backend"]

FROM source AS publish
RUN dotnet publish src/Host/Ledger.Host.csproj --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app
COPY --from=publish /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ledger.Host.dll"]
