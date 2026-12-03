"""Run with --benchmark for timings, or without arguments to verify cache freshness."""
import argparse
import http.client
import json
import secrets
import sqlite3
import statistics
import time
from contextlib import closing

from identity_smoke import run_with_api


INVENTORY = "/api/inventory"
ORDERS = "/api/orders"


def call(client, method, path, status, token=None, body=None):
    headers = {"Authorization": "Bearer " + token} if token else {}
    if body is not None:
        headers["Content-Type"] = "application/json"
    client.request(method, path, json.dumps(body) if body is not None else None, headers)
    response = client.getresponse()
    payload = response.read()
    assert response.status == status, (method, path, response.status, status)
    return payload


def admin_token(client, database):
    credentials = {"email": "cache@example.test", "password": "T9!" + secrets.token_urlsafe(24)}
    call(client, "POST", "/api/auth/register", 201, body={**credentials, "name": "Cache check"})
    with closing(sqlite3.connect(database)) as db, db:
        db.execute("""
            INSERT INTO AspNetUserRoles (UserId, RoleId)
            SELECT u.Id, r.Id FROM AspNetUsers u CROSS JOIN AspNetRoles r
            WHERE u.Email = ? AND r.Name = 'Admin'
        """, (credentials["email"],))
    return json.loads(call(client, "POST", "/api/auth/login", 200, body=credentials))["accessToken"]


def benchmark(port, database):
    with closing(sqlite3.connect(database)) as db, db:
        db.executemany("INSERT INTO Orders (CustomerName, DatePlaced) VALUES (?, '2025-04-05')",
                       [(f"Customer {i}",) for i in range(100)])
        db.executemany("INSERT INTO InventoryItems (Name, Quantity, Location, OrderId) VALUES (?, 5, 'B', ?)",
                       [(f"Cart {i}", 1 if i < 25 else None) for i in range(249)])

    paths = [INVENTORY, ORDERS, ORDERS + "/1"]
    times = {path: [] for path in paths}
    log = database.with_name("api.log")
    with closing(http.client.HTTPConnection("127.0.0.1", port, timeout=10)) as client:
        token = admin_token(client, database)
        for _ in range(10):
            expected = {path: call(client, "GET", path, 200, token) for path in paths}
        assert len(json.loads(expected[INVENTORY])) == 250
        assert len(json.loads(expected[ORDERS])) == 100
        assert len(json.loads(expected[paths[2]])["items"]) == 25
        # Count EF SELECT statements for the measured requests only.
        time.sleep(0.2)
        offset = log.stat().st_size
        for _ in range(120):
            for path in paths:
                start = time.perf_counter_ns()
                data = call(client, "GET", path, 200, token)
                times[path].append((time.perf_counter_ns() - start) / 1_000_000)
                assert data == expected[path]
        time.sleep(0.2)
        with log.open("rb") as stream:
            stream.seek(offset)
            sql = stream.read().decode(errors="replace")
        for path in paths:
            print(f"{path}: median {statistics.median(times[path]):.3f} ms (120 requests)")
        print("EF commands during measured GETs:", sql.count("Executed DbCommand"))


def verify(port, database):
    with closing(http.client.HTTPConnection("127.0.0.1", port, timeout=10)) as client:
        token = admin_token(client, database)

        def get(path):
            return json.loads(call(client, "GET", path, 200, token))

        def create(path, body):
            return json.loads(call(client, "POST", path, 201, token, body))

        assert len(get(INVENTORY)) == 1 and get(ORDERS) == []
        item = create(INVENTORY, {"name": "Cart", "location": "B", "quantity": 2})
        assert item in get(INVENTORY)
        order = create(ORDERS, {"customerName": "Samir", "datePlaced": "2025-04-05", "itemIds": [1, item["itemId"]]})
        detail = f"{ORDERS}/{order['orderId']}"
        assert get(ORDERS) == [order] and len(get(detail)["items"]) == 2
        second = create(ORDERS, {"customerName": "Nora", "datePlaced": "2025-04-06", "itemIds": []})
        second_path = f"{ORDERS}/{second['orderId']}"
        assert get(second_path) == dict(second, items=[])
        assert get(detail)["orderId"] == order["orderId"]
        call(client, "DELETE", second_path, 204, token)
        call(client, "GET", second_path, 404, token)
        assert get(ORDERS) == [order] and len(get(detail)["items"]) == 2
        for path in (INVENTORY, ORDERS, detail):
            call(client, "GET", path, 401)
        call(client, "DELETE", f"{INVENTORY}/{item['itemId']}", 204, token)
        assert len(get(INVENTORY)) == 1 and [i["itemId"] for i in get(detail)["items"]] == [1]

        # An external SQLite write bypasses API invalidation and makes expiry observable.
        with closing(sqlite3.connect(database)) as db, db:
            db.execute("UPDATE Orders SET CustomerName = 'Updated'")
            db.execute("UPDATE InventoryItems SET Quantity = 37 WHERE ItemId = 1")
        for delay, expired in ((0, False), (16, False), (15, True)):
            time.sleep(delay)
            assert (get(INVENTORY)[0]["quantity"] == 37) == expired
            assert (get(ORDERS)[0]["customerName"] == "Updated") == expired
            # The detail remains warm beyond the list TTL; xUnit checks its exact five-minute boundary.
            assert get(detail)["items"][0]["quantity"] != 37
        call(client, "DELETE", detail, 204, token)
        assert get(ORDERS) == []
        call(client, "GET", detail, 404, token)
        assert get(INVENTORY)[0]["quantity"] == 37
    print("PASS writes, linked item deletion, authorization on warm cache, absolute expiry and order deletion")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--benchmark", action="store_true")
    run_with_api(benchmark if parser.parse_args().benchmark else verify)
