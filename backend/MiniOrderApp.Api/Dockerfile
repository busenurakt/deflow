FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY backend/MiniOrderApp.Api/MiniOrderApp.Api.csproj backend/MiniOrderApp.Api/
RUN dotnet restore backend/MiniOrderApp.Api/MiniOrderApp.Api.csproj

COPY backend/MiniOrderApp.Api/ backend/MiniOrderApp.Api/
RUN dotnet publish backend/MiniOrderApp.Api/MiniOrderApp.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MiniOrderApp.Api.dll"]
