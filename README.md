# CoffeeWeb

Вебсистема онлайн-замовлень для кав'ярні: ASP.NET Core 8, SQLite, HTML/CSS/JavaScript.

## Запуск

Потрібен .NET 8 SDK.

```bash
cd CoffeeShopApi
dotnet user-secrets set "Admin:Password" "твій_пароль"
dotnet run --launch-profile http
```

- Сайт: http://localhost:5043
- Панель адміністратора: http://localhost:5043/admin.html (логін `admin`)
- Swagger: http://localhost:5043/swagger
- Перевірка стану: http://localhost:5043/health

База `coffeeshop.db` створюється сама. Логи пишуться у форматі JSON у папку `logs` (`coffeeshop-YYYYMMDD.json`).

## Запуск у Docker

Потрібен лише Docker, .NET ставити не треба.

```bash
cp .env.example .env      # впишіть Jwt__Key і Admin__Password
docker compose up -d --build
```

- Сайт: http://localhost:8080
- Перевірка стану: http://localhost:8080/health (Healthy, тільки якщо є зв'язок з базою)
- Логи (JSON): `docker compose logs -f api`

База і логи лежать у томах `coffee-data` і `coffee-logs`, тому не зникають після перезапуску.

## Тести

```bash
dotnet test
```

## Налаштування

| Змінна | Для чого |
|---|---|
| `Admin__Password` | пароль адміністратора (без нього вхід вимкнений) |
| `Jwt__Key` | ключ токенів, від 32 байтів (якщо не задати, після перезапуску треба увійти знову) |
| `ConnectionStrings__CoffeeShop` | шлях до бази |
