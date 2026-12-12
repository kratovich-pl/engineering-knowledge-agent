# One image per .NET service, chosen by the PROJECT build argument (see docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
WORKDIR /repo
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish "src/EngineeringKnowledgeAgent.$PROJECT" --configuration Release --output /app -p:UseAppHost=false \
    && mv "/app/EngineeringKnowledgeAgent.$PROJECT.dll" /app/app.dll \
    && mv "/app/EngineeringKnowledgeAgent.$PROJECT.runtimeconfig.json" /app/app.runtimeconfig.json \
    && mv "/app/EngineeringKnowledgeAgent.$PROJECT.deps.json" /app/app.deps.json

FROM mcr.microsoft.com/dotnet/aspnet:10.0
# For the health checks of docker-compose.yml.
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "app.dll"]
