FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 9000

ENV DOTNET_GCServer=1 \
    DOTNET_GCHighMemoryPercent=20 \
    DOTNET_GCHeapCount=2 \
    DOTNET_TC_OptimizeForContainer=1 \
    DOTNET_GCHeapHardLimitPercent=75 \
    DOTNET_ThreadPool_ForceMinWorkerThreads=4

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Build.props", "."]
COPY ["nuget.config", "."]
COPY ["Citadel.Agent.WebApi/Citadel.Agent.WebApi.csproj", "Citadel.Agent.WebApi/"]
COPY ["Citadel.Agent.SDK/Citadel.Agent.SDK.csproj", "Citadel.Agent.SDK/"]
COPY ["Citadel.Contracts/Citadel.Hosting/Citadel.Hosting.csproj", "Citadel.Contracts/Citadel.Hosting/"]
COPY ["Citadel.Contracts/Citadel.Hosting.Common/Citadel.Hosting.Common.csproj", "Citadel.Contracts/Citadel.Hosting.Common/"]
RUN dotnet restore "./Citadel.Agent.WebApi/Citadel.Agent.WebApi.csproj"
COPY . .
WORKDIR "/src/Citadel.Agent.WebApi"
RUN dotnet build "./Citadel.Agent.WebApi.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./Citadel.Agent.WebApi.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=true /p:PublishTrimmed=true /p:InvariantGlobalization=true

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Citadel.Agent.WebApi.dll"]