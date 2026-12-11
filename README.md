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

База `coffeeshop.db` створюється сама. Логи лежать у папці `logs`.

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
