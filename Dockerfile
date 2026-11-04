FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/JsonSchemaSimilarity.Api/JsonSchemaSimilarity.Api.csproj", "src/JsonSchemaSimilarity.Api/"]
COPY ["src/JsonSchemaSimilarity.Core/JsonSchemaSimilarity.Core.csproj", "src/JsonSchemaSimilarity.Core/"]
RUN dotnet restore "src/JsonSchemaSimilarity.Api/JsonSchemaSimilarity.Api.csproj"

COPY src/ src/
RUN dotnet publish "src/JsonSchemaSimilarity.Api/JsonSchemaSimilarity.Api.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "JsonSchemaSimilarity.Api.dll"]
