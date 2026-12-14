"""Launch the API twice against an isolated, newly created test database."""
import os
from pathlib import Path
import secrets
import subprocess
import time
from urllib.error import URLError
from urllib.request import urlopen

from api import BASE, check, request

api_dir = Path(__file__).resolve().parents[1] / "CactiShop.Api"
connection = os.environ["ConnectionStrings__DefaultConnection"]
if "Database=shop_ci;" not in connection or not connection.startswith("Host=127.0.0.1;"):
    raise SystemExit("Use a disposable local shop_ci database.")

env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Development",
           ASPNETCORE_URLS=BASE.rstrip("/"), Jwt__Key=secrets.token_hex(32),
           Database__RecreateOnStartup="false", Logging__LogLevel__Default="Warning")
for initial in (True, False):
    process = subprocess.Popen(["dotnet", "bin/Release/net10.0/CactiShop.Api.dll"],
                               cwd=api_dir, env=env)
    try:
        for attempt in range(120):
            if process.poll() is not None:
                raise RuntimeError("API exited before startup")
            try:
                with urlopen(BASE + "api/catalog/1", timeout=3):
                    break
            except URLError:
                time.sleep(0.5)
        else:
            raise TimeoutError("API did not start")

        if initial:
            check()
        else:
            token = request("auth/login", None, "POST", dict(login="buyer1", password="buyer1"))["authToken"]
            assert len(request("orders", token)) == 2
            assert len(request("favorites", token)) == 1
            print("Persistence after restart OK")
    finally:
        if process.poll() is None:
            process.terminate()
            process.wait(timeout=15)
