# syntax=docker/dockerfile:1.7
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
RUN apt-get update \
	&& apt-get install -y --no-install-recommends curl \
	&& rm -rf /var/lib/apt/lists/*

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY OrderService.sln ./
COPY OrderService.Api/OrderService.Api.csproj OrderService.Api/
COPY OrderService.Infrastructure/OrderService.Infrastructure.csproj OrderService.Infrastructure/
COPY OrderService.Shared/OrderService.Shared.csproj OrderService.Shared/
COPY OrderService.Worker/OrderService.Worker.csproj OrderService.Worker/
RUN dotnet restore OrderService.Api/OrderService.Api.csproj
COPY . .
RUN dotnet publish OrderService.Api/OrderService.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish ./
ENTRYPOINT ["dotnet", "OrderService.Api.dll"]
