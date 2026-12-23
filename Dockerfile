# Етап 1: збірка. Тут є повний .NET SDK.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
# Спочатку тільки файли залежностей, щоб Docker кешував restore
COPY CoffeeShopApi/CoffeeShopApi.csproj CoffeeShopApi/packages.lock.json CoffeeShopApi/
RUN dotnet restore CoffeeShopApi/CoffeeShopApi.csproj --locked-mode
COPY CoffeeShopApi/ CoffeeShopApi/
RUN dotnet publish CoffeeShopApi/CoffeeShopApi.csproj -c Release -o /out --no-restore

# Етап 2: запуск. Лише runtime, без SDK, тому образ менший.
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /app/data /app/logs && chown -R app:app /app
USER app
ENV ASPNETCORE_ENVIRONMENT=Production \
    ConnectionStrings__CoffeeShop="Data Source=/app/data/coffeeshop.db"
EXPOSE 8080
# Хостинг (Render) передає порт у змінній PORT, локально беремо 8080
CMD ["sh", "-c", "ASPNETCORE_HTTP_PORTS=${PORT:-8080} exec dotnet CoffeeShopApi.dll"]
