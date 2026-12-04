FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props ./
COPY src/VinylTracker.Domain/VinylTracker.Domain.csproj src/VinylTracker.Domain/
COPY src/VinylTracker.Application/VinylTracker.Application.csproj src/VinylTracker.Application/
COPY src/VinylTracker.Infrastructure/VinylTracker.Infrastructure.csproj src/VinylTracker.Infrastructure/
COPY src/VinylTracker.Api/VinylTracker.Api.csproj src/VinylTracker.Api/
RUN dotnet restore src/VinylTracker.Api/VinylTracker.Api.csproj

COPY src/ src/
RUN dotnet publish src/VinylTracker.Api/VinylTracker.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "VinylTracker.Api.dll"]
