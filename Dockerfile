# One image serves the Angular app, the REST API and the SignalR hub from the same origin.

# 1. Build the Angular client
FROM node:22-alpine AS client
WORKDIR /client
COPY client/package.json client/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY client/ ./
RUN npm run build

# 2. Build the .NET server
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS server
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1
COPY server/src/PlanningPoker.Api/PlanningPoker.Api.csproj src/PlanningPoker.Api/
RUN dotnet restore src/PlanningPoker.Api/PlanningPoker.Api.csproj
COPY server/src/ src/
RUN dotnet publish src/PlanningPoker.Api/PlanningPoker.Api.csproj -c Release -o /app --no-restore

# 3. Runtime: the client's static files go into the server's wwwroot
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=server /app .
COPY --from=client /client/dist/client/browser ./wwwroot
USER $APP_UID
# Hosts such as Vercel, Render and Railway pass the port in $PORT; default to 8080 elsewhere.
ENTRYPOINT ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet PlanningPoker.Api.dll"]
