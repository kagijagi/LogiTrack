"""Verify committed state across two real API restarts on the same disposable SQLite file."""
from contextlib import closing
from http.client import HTTPConnection
import json

from cache_smoke import INVENTORY, ORDERS, admin_token, call
from identity_smoke import run_with_api


def main():
    token = None
    item = None
    summary = None
    detail = None

    def create_and_warm(port, database):
        nonlocal token, item, summary, detail
        with closing(HTTPConnection("127.0.0.1", port, timeout=10)) as client:
            token = admin_token(client, database)
            body = {"name": "Cart", "location": "B", "quantity": 7}
            call(client, "POST", INVENTORY, 400, token, {**body, "quantity": -1})
            item = json.loads(call(client, "POST", INVENTORY, 201, token, body))
            order = {"customerName": "Samir", "datePlaced": "2025-04-05", "itemIds": [1, item["itemId"]]}
            for ids, status in [([1, 1], 400), ([-1], 400), ([1, 99999], 404)]:
                call(client, "POST", ORDERS, status, token, {**order, "itemIds": ids})

            summary = json.loads(call(client, "POST", ORDERS, 201, token, order))
            call(client, "POST", ORDERS, 409, token, order)
            assert json.loads(call(client, "GET", ORDERS, 200, token)) == [summary]
            assert item in json.loads(call(client, "GET", INVENTORY, 200, token))
            detail = json.loads(call(client, "GET", f"{ORDERS}/{summary['orderId']}", 200, token))
            assert [i["itemId"] for i in detail["items"]] == order["itemIds"]
            assert detail["items"][1] == item

    def recover_and_delete(port, _database):
        path = f"{ORDERS}/{summary['orderId']}"
        with closing(HTTPConnection("127.0.0.1", port, timeout=10)) as client:
            call(client, "GET", path, 401)
            assert json.loads(call(client, "GET", path, 200, token)) == detail
            assert json.loads(call(client, "GET", ORDERS, 200, token)) == [summary]
            assert item in json.loads(call(client, "GET", INVENTORY, 200, token))
            call(client, "DELETE", path, 204, token)
            call(client, "GET", path, 404, token)
            call(client, "DELETE", f"{INVENTORY}/{item['itemId']}", 204, token)

    def verify_deletions(port, _database):
        with closing(HTTPConnection("127.0.0.1", port, timeout=10)) as client:
            assert json.loads(call(client, "GET", ORDERS, 200, token)) == []
            call(client, "GET", f"{ORDERS}/{summary['orderId']}", 404, token)
            stock = json.loads(call(client, "GET", INVENTORY, 200, token))
            assert stock == [detail["items"][0]]

    run_with_api(create_and_warm, recover_and_delete, verify_deletions)
    print("PASS validation, atomic order creation, cold-cache recovery and durable deletions across two restarts")


if __name__ == "__main__":
    main()
