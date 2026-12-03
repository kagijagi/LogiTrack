"""Run after a Release build. Uses only loopback HTTP and a disposable SQLite file."""
import base64
import http.client
import json
import os
from pathlib import Path
import re
import secrets
import sqlite3
import subprocess
import tempfile
import time
import uuid
from contextlib import closing
from concurrent.futures import ThreadPoolExecutor

API = Path(__file__).resolve().parents[1] / "LogiTrack.API"
ISSUER = "LogiTrack.Smoke"
AUDIENCE = "LogiTrack.Smoke.API"


def verify(port, database):
    def request(method, path, expected, token=None, body=None):
        headers = {}
        if token:
            headers["Authorization"] = "Bearer " + token
        if body is not None:
            headers["Content-Type"] = "application/json"
        with closing(http.client.HTTPConnection("127.0.0.1", port, timeout=15)) as client:
            client.request(method, path, json.dumps(body) if body is not None else None, headers)
            response = client.getresponse()
            data = response.read()
            if isinstance(expected, tuple):
                assert response.status in expected, (method, path, expected, response.status)
                return response.status
            assert response.status == expected, (method, path, expected, response.status)
            assert not response.getheader("Set-Cookie")
            return json.loads(data) if data else None

    inventory = "/api/inventory"
    orders = "/api/orders"
    register = "/api/auth/register"
    login = "/api/auth/login"
    password = "T9!" + secrets.token_urlsafe(24)
    tokens = {}
    for role in ("Member", "Manager", "Admin"):
        email = role.lower() + "@example.test"
        credentials = {"email": email, "password": password}
        user = request("POST", register, 201, body={"name": role, **credentials})
        user_id = uuid.UUID(user["id"])
        assert set(user) == {"id", "name", "email"} and user_id.int != 0
        request("POST", register, 409, body={"name": role, "email": email.upper(), "password": password})
        if role != "Member":
            # Trusted test fixture: grant a seeded role before the user signs in.
            with closing(sqlite3.connect(database)) as db, db:
                cursor = db.execute("""
                    INSERT INTO AspNetUserRoles (UserId, RoleId)
                    SELECT u.Id, r.Id FROM AspNetUsers u CROSS JOIN AspNetRoles r
                    WHERE u.NormalizedEmail = ? AND r.Name = ?
                """, (email.upper(), role))
                assert cursor.rowcount == 1
        token = request("POST", login, 200, body={**credentials, "email": email.upper()})["accessToken"]
        claims = json.loads(base64.urlsafe_b64decode(token.split(".")[1] + "==="))
        assert claims["iss"] == ISSUER and claims["aud"] == AUDIENCE
        assert uuid.UUID(claims["userId"]) == user_id and claims["exp"] - claims["nbf"] == 600 * 60
        assert claims.get("role") == (None if role == "Member" else role)
        tokens[role] = token

    unknown = request("POST", login, 401, body={"email": "unknown@example.test", "password": password})
    wrong = request("POST", login, 401, body={"email": "admin@example.test", "password": "wrong"})
    assert wrong["detail"] == unknown["detail"]
    request("POST", register, 400, body={"name": "Weak", "email": "weak@example.test", "password": "a"})
    same_user = {"name": "Race", "email": "race@example.test", "password": password}
    with ThreadPoolExecutor(max_workers=3) as pool:
        attempts = [pool.submit(request, "POST", register, (201, 409), body=same_user) for _ in range(3)]
        assert sorted(attempt.result() for attempt in attempts) == [201, 409, 409]
    print("PASS registration, GUID, unique email, password policy, login errors, JWT roles and expiry")

    item = {"name": "Cart", "quantity": 2, "location": "Warehouse B"}
    order = {"customerName": "Samir", "datePlaced": "2025-04-05", "itemIds": []}
    for method, path, body in [("GET", inventory, None), ("POST", inventory, item),
                               ("DELETE", inventory + "/1", None), ("GET", orders, None),
                               ("POST", orders, order), ("GET", orders + "/1", None),
                               ("DELETE", orders + "/1", None)]:
        request(method, path, 401, body=body)
        request(method, path, 200 if path == inventory and method == "GET" else 403, tokens["Member"], body)

    request("GET", inventory, 401, "invalid-token")
    for role in ("Manager", "Admin"):
        token = tokens[role]
        item_id = request("POST", inventory, 201, token, item)["itemId"]
        assert any(row["itemId"] == item_id for row in request("GET", inventory, 200, token))
        created = request("POST", orders, 201, token, {**order, "itemIds": [1, item_id]})
        order_path = orders + "/" + str(created["orderId"])
        assert created in request("GET", orders, 200, token)
        assert [i["itemId"] for i in request("GET", order_path, 200, token)["items"]] == [1, item_id]
        request("DELETE", order_path, 204, token)
        request("DELETE", inventory + "/" + str(item_id), 403 if role == "Manager" else 204, token)

    spec = request("GET", "/swagger/v1/swagger.json", 200)
    assert spec["components"]["securitySchemes"]["Bearer"]["scheme"] == "bearer"
    for path, operations in spec["paths"].items():
        for operation in operations.values():
            security = operation.get("security", spec.get("security"))
            assert security == ([] if path.startswith("/api/auth/") else [{"Bearer": []}]), path
    print("PASS all seven business endpoints for anonymous, roleless, Manager and Admin; Swagger Bearer")


def run_with_api(check, *after_restart):
    with tempfile.TemporaryDirectory(prefix="logitrack-identity-") as folder:
        database = Path(folder) / "smoke.db"
        env = dict(os.environ, ASPNETCORE_ENVIRONMENT="Development", DOTNET_ENVIRONMENT="Development",
                   ConnectionStrings__LogiTrack=f"Data Source={database}", JwtOptions__SecretKey=secrets.token_urlsafe(48),
                   JwtOptions__Issuer=ISSUER, JwtOptions__Audience=AUDIENCE)
        subprocess.run(["dotnet", "ef", "database", "update", "--configuration", "Release", "--no-build",
                        "--project", "../LogiTrack.DataAccess", "--startup-project", "."],
                       cwd=API, env=env, stdout=subprocess.DEVNULL, check=True)
        for scenario in (check, *after_restart):
            run_process(scenario, database, env)


def run_process(check, database, env):
    log = database.with_name("api.log")
    with log.open("w") as out, subprocess.Popen(
        ["dotnet", "bin/Release/net10.0/LogiTrack.API.dll", "--urls", "http://127.0.0.1:0"],
        cwd=API, env=env, stdout=out, stderr=subprocess.STDOUT
    ) as app:
        try:
            deadline = time.monotonic() + 20
            while app.poll() is None and time.monotonic() < deadline:
                match = re.search(r"Now listening on: http://127\.0\.0\.1:(\d+)", log.read_text(errors="replace"))
                if match:
                    check(int(match[1]), database)
                    return
                time.sleep(0.1)
            raise RuntimeError("API failed to start: " + log.read_text(errors="replace"))
        finally:
            if app.poll() is None:
                app.terminate()
            app.wait(timeout=10)


if __name__ == "__main__":
    run_with_api(verify)
