# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
RUN apt-get update \
    && apt-get install -y --no-install-recommends clang zlib1g-dev \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /src
COPY src/KindleDashboard/KindleDashboard.csproj src/KindleDashboard/
RUN dotnet restore src/KindleDashboard/KindleDashboard.csproj -r linux-x64

COPY src/KindleDashboard/ src/KindleDashboard/
RUN dotnet publish src/KindleDashboard/KindleDashboard.csproj \
    -c Release \
    -r linux-x64 \
    --self-contained true \
    -o /app/publish \
    /p:PublishAot=true \
    /p:StripSymbols=true

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends wget tzdata \
    && rm -rf /var/lib/apt/lists/* \
    && ln -snf /usr/share/zoneinfo/Europe/Warsaw /etc/localtime \
    && echo Europe/Warsaw > /etc/timezone

WORKDIR /app
COPY --from=build /app/publish .

ENV DASHBOARD_PORT=8080 \
    DASHBOARD_TIMEZONE=Europe/Warsaw \
    TZ=Europe/Warsaw \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1

EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=15s --retries=3 \
    CMD wget -qO- http://127.0.0.1:8080/health || exit 1

ENTRYPOINT ["./KindleDashboard"]
