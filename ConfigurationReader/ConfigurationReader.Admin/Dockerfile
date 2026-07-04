FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["ConfigurationReader.Admin/ConfigurationReader.Admin.csproj", "ConfigurationReader.Admin/"]
COPY ["ConfigurationReader/ConfigurationReader.csproj", "ConfigurationReader/"]

RUN dotnet restore "ConfigurationReader.Admin/ConfigurationReader.Admin.csproj"

COPY . .
RUN dotnet publish "ConfigurationReader.Admin/ConfigurationReader.Admin.csproj" \
    --configuration Release \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "ConfigurationReader.Admin.dll"]
