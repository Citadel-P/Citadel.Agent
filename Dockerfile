FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine-aot AS restore
ENV NBGV_GitEngine=Disabled
RUN apk add --no-cache clang lld musl-dev libc6-compat docker-cli docker-cli-compose restic

WORKDIR /src

COPY ["nuget.config", "."]
COPY ["Directory.Build.props", "."]
COPY ["Directory.Packages.props", "."]

COPY ["src/Citadel.Agent.WebApi/Citadel.Agent.WebApi.csproj", "Citadel.Agent.WebApi/"]
COPY ["src/Citadel.Agent.VolumeHelper/Citadel.Agent.VolumeHelper.csproj", "Citadel.Agent.VolumeHelper/"]
COPY ["src/Citadel.Agent.Application/Citadel.Agent.Application.csproj", "Citadel.Agent.Application/"]

COPY ["src/Citadel.Contracts/Directory.Build.props", "Citadel.Contracts/"]
COPY ["src/Citadel.Contracts/Directory.Packages.props", "Citadel.Contracts/"]

COPY ["src/Citadel.Contracts/src/Citadel.Hosting/Citadel.Hosting.csproj", "Citadel.Contracts/src/Citadel.Hosting/"]
COPY ["src/Citadel.Contracts/src/Citadel.Hosting.Common/Citadel.Hosting.Common.csproj", "Citadel.Contracts/src/Citadel.Hosting.Common/"]
COPY ["src/Citadel.Contracts/src/Citadel.Hosting.DockerClient/Citadel.Hosting.DockerClient.csproj", "Citadel.Contracts/src/Citadel.Hosting.DockerClient/"]

# Restore
RUN dotnet restore "Citadel.Agent.WebApi/Citadel.Agent.WebApi.csproj" -r linux-musl-x64 \
    && dotnet restore "Citadel.Agent.VolumeHelper/Citadel.Agent.VolumeHelper.csproj" -r linux-musl-x64

FROM restore AS build

# Copy full source
COPY src/ .

WORKDIR /src/Citadel.Agent.WebApi

ARG VERSION=0.0.0-local
ARG ASSEMBLY_VERSION=0.0.0.0
ARG FILE_VERSION=0.0.0.0
ARG INFORMATIONAL_VERSION=0.0.0-local

# Publish agent and volume helper
RUN dotnet publish Citadel.Agent.WebApi.csproj --no-restore -c Release -o /app/publish \
    -r linux-musl-x64 --self-contained true /p:StripSymbols=true \
    /p:Version="${VERSION}" /p:PackageVersion="${VERSION}" \
    /p:AssemblyVersion="${ASSEMBLY_VERSION}" /p:FileVersion="${FILE_VERSION}" \
    /p:InformationalVersion="${INFORMATIONAL_VERSION}" \
     && rm -f /app/publish/*.dbg

WORKDIR /src/Citadel.Agent.VolumeHelper
RUN dotnet publish Citadel.Agent.VolumeHelper.csproj --no-restore -c Release -o /app/helper-publish \
    -r linux-musl-x64 --self-contained true /p:StripSymbols=true \
    /p:Version="${VERSION}" /p:PackageVersion="${VERSION}" \
    /p:AssemblyVersion="${ASSEMBLY_VERSION}" /p:FileVersion="${FILE_VERSION}" \
    /p:InformationalVersion="${INFORMATIONAL_VERSION}" \
     && rm -rf /app/publish/refs \
     && rm -f /app/helper-publish/*.dbg

# Final stage
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-alpine AS final
WORKDIR /app

# Copy and run deps
COPY src/Citadel.Contracts/install-deps.sh .
RUN apk add --no-cache bash \
    && chmod +x install-deps.sh \
    && ./install-deps.sh \
    && rm install-deps.sh

COPY src/Citadel.Contracts/starship.toml /root/.config/starship.toml
ENV STARSHIP_CONFIG=/root/.config/starship.toml

# Copy the published self-contained binary
COPY --from=build /app/publish .
COPY --from=build /app/helper-publish/Citadel.Agent.VolumeHelper .

EXPOSE 9000

ENTRYPOINT ["./Citadel.Agent.WebApi"]
