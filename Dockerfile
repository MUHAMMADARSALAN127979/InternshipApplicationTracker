
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY InternshipTracker.NotificationServer/InternshipTracker.NotificationServer.csproj InternshipTracker.NotificationServer/
RUN dotnet restore InternshipTracker.NotificationServer/InternshipTracker.NotificationServer.csproj

COPY InternshipTracker.NotificationServer/ InternshipTracker.NotificationServer/

WORKDIR /src/InternshipTracker.NotificationServer
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 5000

ENTRYPOINT ["dotnet", "InternshipTracker.NotificationServer.dll"]
