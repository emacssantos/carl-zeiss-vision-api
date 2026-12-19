# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . ./
RUN dotnet restore 1.SL/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj
RUN dotnet publish 1.SL/CarlZeiss.Vision.Api/CarlZeiss.Vision.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "CarlZeiss.Vision.Api.dll"]