FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY NuGet.Config ./
COPY backend/LeaveEase.Api/LeaveEase.Api.csproj backend/LeaveEase.Api/
RUN dotnet restore backend/LeaveEase.Api/LeaveEase.Api.csproj --configfile NuGet.Config

COPY backend/LeaveEase.Api/ backend/LeaveEase.Api/
RUN dotnet publish backend/LeaveEase.Api/LeaveEase.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LeaveEase.Api.dll"]
