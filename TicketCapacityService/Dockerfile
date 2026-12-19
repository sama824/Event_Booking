FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app

EXPOSE 5212
ENV ASPNETCORE_URLS=http://+:5212

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["TicketCapacityService/TicketCapacityService.csproj", "TicketCapacityService/"]
RUN dotnet restore "TicketCapacityService/TicketCapacityService.csproj"

COPY . .
WORKDIR /src/TicketCapacityService

RUN dotnet publish "TicketCapacityService.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM base AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "TicketCapacityService.dll"]