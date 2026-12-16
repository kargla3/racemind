FROM ubuntu:24.04 AS build

ENV DEBIAN_FRONTEND=noninteractive

RUN apt-get update \
    && apt-get install --yes --no-install-recommends \
        ca-certificates \
        libgssapi-krb5-2 \
        wget \
    && wget --no-verbose https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb \
        --output-document /tmp/packages-microsoft-prod.deb \
    && dpkg --install /tmp/packages-microsoft-prod.deb \
    && rm /tmp/packages-microsoft-prod.deb \
    && apt-get update \
    && apt-get install --yes --no-install-recommends dotnet-sdk-10.0 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /src

COPY RaceMind.sln Directory.Build.props ./
COPY src/RaceMind.Api/RaceMind.Api.csproj src/RaceMind.Api/
COPY src/RaceMind.Application/RaceMind.Application.csproj src/RaceMind.Application/
COPY src/RaceMind.Infrastructure/RaceMind.Infrastructure.csproj src/RaceMind.Infrastructure/
COPY tests/RaceMind.UnitTests/RaceMind.UnitTests.csproj tests/RaceMind.UnitTests/

RUN dotnet restore RaceMind.sln

COPY . .
RUN dotnet tool restore
RUN dotnet publish src/RaceMind.Api/RaceMind.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM ubuntu:24.04 AS runtime

ENV DEBIAN_FRONTEND=noninteractive

RUN apt-get update \
    && apt-get install --yes --no-install-recommends \
        ca-certificates \
        libgssapi-krb5-2 \
        wget \
    && wget --no-verbose https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb \
        --output-document /tmp/packages-microsoft-prod.deb \
    && dpkg --install /tmp/packages-microsoft-prod.deb \
    && rm /tmp/packages-microsoft-prod.deb \
    && apt-get update \
    && apt-get install --yes --no-install-recommends aspnetcore-runtime-10.0 \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "RaceMind.Api.dll"]
