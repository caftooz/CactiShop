# Демонстрация CactiShop на Windows x64

Распакуйте архив целиком. Для запуска нужны .NET Desktop Runtime 10, ASP.NET Core Runtime 10 и PostgreSQL. Используйте отдельную учебную базу и локальное подключение. Тестовые аккаунты доступны всем, кто знает демонстрационные данные.

**В Development по умолчанию включён `Database:RecreateOnStartup`. При каждом запуске API удаляет указанную базу, применяет миграции и загружает демонстрационные данные.** Используйте отдельную учебную базу. Для сохранения данных перед запуском API выполните в том же окне PowerShell `$env:Database__RecreateOnStartup = "false"`.

Откройте PowerShell в распакованной папке и выполните команды ниже. Укажите строку подключения вида `Host=localhost;Database=cactishop_demo;Username=postgres;Password=ваш_пароль`. Введённую строку получает только текущий процесс и его дочерние процессы.

```powershell
$env:ConnectionStrings__DefaultConnection = [System.Net.NetworkCredential]::new('', (Read-Host "Подключение PostgreSQL" -AsSecureString)).Password
$env:Jwt__Key = [guid]::NewGuid().ToString("N") + [guid]::NewGuid().ToString("N")
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://127.0.0.1:5022"
Set-Location Api
.\CactiShop.Api.exe
```

Дождитесь старта сервера. В другом окне PowerShell из папки архива запустите клиент.

```powershell
$env:Api__BaseUrl = "http://127.0.0.1:5022/"
.\Desktop\CactiShop.Desktop.exe
```

Логин и пароль покупателя — user и user, администратора — admin и admin. Для остановки API нажмите Ctrl+C в первом окне.

Для автономной проверки только интерфейса в отдельном окне PowerShell можно задать `$env:Api__UseFake = "true"` перед запуском клиента. Данные этого режима хранятся в памяти.
