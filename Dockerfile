# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CarlZeissVisionApi.slnx ./
COPY src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj src/CarlZeiss.Vision.Api/
RUN dotnet restore src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj
COPY src/ src/
RUN dotnet publish src/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "CarlZeiss.Vision.Api.dll"]