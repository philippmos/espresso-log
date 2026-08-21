FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /src

COPY src/EspressoLog.Web/EspressoLog.Web.csproj EspressoLog.Web/
RUN dotnet restore EspressoLog.Web/EspressoLog.Web.csproj -a $TARGETARCH

COPY src/EspressoLog.Web/ EspressoLog.Web/
RUN dotnet publish EspressoLog.Web/EspressoLog.Web.csproj \
    -a $TARGETARCH -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

RUN mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown -R app:app /home/app/.aspnet

USER $APP_UID
EXPOSE 8080

ENTRYPOINT ["dotnet", "EspressoLog.Web.dll"]
