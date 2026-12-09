# Multi-stage build para Qhatu.Api (.NET 10 JIT estándar sobre noble-chiseled)
# Contexto de build esperado: raíz del repositorio (.)
FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
WORKDIR /src

# Copiar Directory.Build.props antes de restore para heredar net10.0, Nullable y TreatWarningsAsErrors
COPY ["backend/Directory.Build.props", "backend/"]
COPY ["backend/Qhatu.Api/Qhatu.Api.csproj", "backend/Qhatu.Api/"]
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet restore "backend/Qhatu.Api/Qhatu.Api.csproj"

COPY backend/Qhatu.Api/ backend/Qhatu.Api/
WORKDIR /src/backend/Qhatu.Api
RUN --mount=type=cache,id=nuget,target=/root/.nuget/packages \
    dotnet publish "Qhatu.Api.csproj" -c Release -o /app/publish --no-restore \
      /p:UseAppHost=false \
      /p:DebugType=None \
      /p:DebugSymbols=false \
    && find /app/publish -name "*.pdb" -delete

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_TieredCompilation=1 \
    DOTNET_TieredPGO=1 \
    DOTNET_gcServer=0 \
    DOTNET_GCConserveMemory=9 \
    DOTNET_GCHeapHardLimit=0x6400000

EXPOSE 8080
COPY --link --from=build --chown=$APP_UID:$APP_UID /app/publish .

USER $APP_UID
ENTRYPOINT ["dotnet", "Qhatu.Api.dll"]
