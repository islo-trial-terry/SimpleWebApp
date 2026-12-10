# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/SimpleWebApp/SimpleWebApp.csproj src/SimpleWebApp/
RUN dotnet restore src/SimpleWebApp/SimpleWebApp.csproj
COPY .editorconfig ./
COPY src/ src/
RUN dotnet publish src/SimpleWebApp -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app .
USER $APP_UID
ENTRYPOINT ["dotnet", "SimpleWebApp.dll"]
