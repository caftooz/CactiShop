# CactiShop

Учебный магазин на WPF, ASP.NET Core 10 и PostgreSQL. В каталоге можно найти товар, прочитать отзывы и посмотреть остаток. После входа доступны избранное, корзина, быстрая покупка и история заказов. Администратор управляет ассортиментом, ПВЗ, отзывами и статусами заказов.

![Каталог](docs/catalog.png)

## Запуск на Windows

Нужны стабильный .NET SDK 10 и локальный PostgreSQL.

**В Development по умолчанию включён `Database:RecreateOnStartup`. При каждом запуске API удаляет указанную базу, применяет миграции и загружает демонстрационные данные.** Используйте отдельную учебную базу. Для сохранения данных перед запуском API выполните в том же окне PowerShell `$env:Database__RecreateOnStartup = "false"`.

У роли должны быть права на создание базы или пустая база с правами на создание таблиц. Перед обновлением имеющейся базы сделайте резервную копию. Миграция Marketplace заменяет сохранённое среднее оценкой по отзывам и вводит уникальные логины и пары «пользователь, товар» для отзывов.

В PowerShell из корня проекта соберите решение. Укажите параметры своей тестовой базы в текущем сеансе. Пример использует loopback без TLS только для локальной демонстрации.

```powershell
dotnet build CactiShop.slnx -c Release
$env:ConnectionStrings__DefaultConnection = Read-Host "Строка подключения PostgreSQL" -MaskInput
$env:Jwt__Key = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
dotnet run --project CactiShop.Api -c Release --launch-profile http
```

Пример строки подключения — `Host=localhost;Database=cactishop_demo;Username=postgres;Password=ваш_пароль`. Параметр `-MaskInput` требует PowerShell 7.1+. Для Windows PowerShell 5.1 используйте [User Secrets](CONTRIBUTING.md).

Во втором окне PowerShell запустите клиент.

```powershell
$env:Api__BaseUrl = "http://localhost:5022/"
dotnet run --project CactiShop.Desktop -c Release
```

По умолчанию клиент подключается к HTTPS на порту 7204. Для этого варианта запустите сервер с профилем `https` и настройте доверенный сертификат разработки. Демонстрационные пары логина и пароля — `user / user` и `admin / admin`. Не используйте демонстрационный режим на публичном сервере.

## Проверка и сборка

```powershell
dotnet run --project tests/CactiShop.Smoke -c Release
dotnet format CactiShop.slnx --verify-no-changes
dotnet publish CactiShop.Api -c Release -o dist/Api
dotnet publish CactiShop.Desktop -c Release -o dist/Desktop
```

По умолчанию WPF-тест использует данные в памяти. Для запуска с реальным API задайте `Api__UseFake=false` и `Api__BaseUrl` для отдельной свежей демонстрационной базы. Тест создаёт заказы. Интеграционные проверки API запускаются отдельно через `python tests/run_api.py` после сборки Release. Для них нужна пустая база с подключением вида `Host=127.0.0.1;Database=shop_ci;Username=postgres;Password=…`. Проверки меняют данные только в тестовой среде.

В [GitHub Actions](https://github.com/caftooz/CactiShop/actions) задание build проверяет WPF, форматирование и выпускает архив CactiShop-Windows. Задание api поднимает PostgreSQL и проверяет HTTP-запросы и сохранность данных при перезапуске. Выкладка на внешний сервер не настроена.

## Документация

- [Схема данных, взаимодействие компонентов и маршруты API](docs/architecture.md)
- [Карточка товара](docs/details.png), [оформление](docs/checkout.png), [управление](docs/admin.png)
- [Работа с ветками](CONTRIBUTING.md)
- [Добавление страниц клиента](docs/desktop.md)
