import urllib.request
import urllib.error
import json
import time

base_url = "http://localhost:5041"
restaurant_id = "c3333333-3333-3333-3333-333333333333"

print("Waiting 4 seconds for the server to start up...")
time.sleep(4)

# ─────────────────────────────────────────────
# Helpers
# ─────────────────────────────────────────────

def post(url, payload, token=None):
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(url, data=req_data, headers={'Content-Type': 'application/json'})
    if token:
        req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode('utf-8'))

def get(url, token=None):
    req = urllib.request.Request(url)
    if token:
        req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode('utf-8'))

def put(url, payload, token=None):
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(url, data=req_data, method='PUT', headers={'Content-Type': 'application/json'})
    if token:
        req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode('utf-8'))

def expect_403(url, token):
    req = urllib.request.Request(url)
    req.add_header("Authorization", f"Bearer {token}")
    try:
        with urllib.request.urlopen(req) as r:
            return False, r.status
    except urllib.error.HTTPError as e:
        return True, e.code

# ─────────────────────────────────────────────
# 1. Login as Owner
# ─────────────────────────────────────────────
print("\n--- 1. Logging in as Restaurant Owner ---")
login_res = post(f"{base_url}/api/auth/login", {"email": "owner@restaurantbot.com", "password": "OwnerP@ss123"})
token = login_res["data"]["token"]
print(f"Login Success! Token: {token[:15]}...")

# ─────────────────────────────────────────────
# 2. Prep: create customer, add to cart, checkout to generate a test order
# ─────────────────────────────────────────────
print("\n--- 2. Creating test customer + cart + checkout ---")
unique_email = f"dash.test.{int(time.time())}@example.com"
cust_res = post(f"{base_url}/api/customer", {
    "restaurantId": restaurant_id, "firstName": "Dash", "lastName": "Tester",
    "phoneNumber": "555-000-9999", "email": unique_email
})
customer_id = cust_res["data"]["id"]
print(f"Customer: {customer_id}")

# Browse menu to get IDs
menu_res = get(f"{base_url}/api/customer/menu?restaurantId={restaurant_id}")
biryani = next(i for i in menu_res["data"]["menuItems"] if i["name"] == "Chicken Dum Biryani")
biryani_id = biryani["id"]
medium_id = next(s["id"] for s in biryani["spiceLevels"] if s["name"] == "Medium")
egg_id = next(a["id"] for a in biryani["addOns"] if a["name"] == "Extra Egg")

post(f"{base_url}/api/cart/items", {
    "customerId": customer_id, "menuItemId": biryani_id, "quantity": 1,
    "spiceLevelId": medium_id, "addOnIds": [egg_id], "specialInstructions": "Test"
}, token=None)

checkout_res = post(f"{base_url}/api/orders/checkout", {
    "customerId": customer_id, "paymentMethod": "Card",
    "pickupTime": None, "customerNotes": "Dashboard test order"
})
order_id = checkout_res["data"]["orderId"]
order_number = checkout_res["data"]["orderNumber"]
print(f"Checkout Success! Order: {order_number} (ID: {order_id})")

# ─────────────────────────────────────────────
# 3. GET /api/dashboard/{restaurantId}/summary
# ─────────────────────────────────────────────
print("\n--- 3. Dashboard Summary ---")
summary_res = get(f"{base_url}/api/dashboard/{restaurant_id}/summary", token)
s = summary_res["data"]
print(f"Restaurant: {s['restaurantName']} | IsOpen: {s['isOpen']}")
print(f"Total Orders Today: {s['totalOrdersToday']} | New: {s['newOrdersCount']} | Completed: {s['completedOrdersCount']}")
print(f"Total Sales Today: ${s['totalSalesToday']} | Average: ${s['averageOrderValue']}")
assert s["newOrdersCount"] >= 1, "Expected at least 1 New order"
assert s["isOpen"] == True
print("[OK] Summary returned correct counts")

# ─────────────────────────────────────────────
# 4. GET orders — all orders (no filter)
# ─────────────────────────────────────────────
print("\n--- 4. Order Queue — All Orders ---")
queue_res = get(f"{base_url}/api/dashboard/{restaurant_id}/orders?pageNumber=1&pageSize=10", token)
print(f"Total Records: {queue_res['totalRecords']} | Page: {queue_res['pageNumber']} / {queue_res['totalPages']}")
assert queue_res["totalRecords"] >= 1
print("[OK] Queue returned paginated results")

# ─────────────────────────────────────────────
# 5. GET orders — filtered by New
# ─────────────────────────────────────────────
print("\n--- 5. Order Queue — Filtered by New ---")
new_res = get(f"{base_url}/api/dashboard/{restaurant_id}/orders?status=New&pageNumber=1&pageSize=10", token)
print(f"New Orders: {new_res['totalRecords']}")
found = any(o["orderId"] == order_id for o in (new_res["data"] or []))
assert found, f"Expected new order {order_id} in New filter results"
print("[OK] Status filter working — new order found in New queue")

# ─────────────────────────────────────────────
# 6. GET orders — filtered by Completed (should not have our new order)
# ─────────────────────────────────────────────
print("\n--- 6. Order Queue — Filtered by Completed ---")
completed_res = get(f"{base_url}/api/dashboard/{restaurant_id}/orders?status=Completed&pageNumber=1&pageSize=10", token)
found_in_completed = any(o["orderId"] == order_id for o in (completed_res["data"] or []))
assert not found_in_completed, "New order should NOT appear in Completed filter"
print(f"[OK] Completed filter correct — order not yet completed. Completed count: {completed_res['totalRecords']}")

# ─────────────────────────────────────────────
# 7. GET order detail
# ─────────────────────────────────────────────
print("\n--- 7. Order Detail ---")
detail_res = get(f"{base_url}/api/dashboard/{restaurant_id}/orders/{order_id}", token)
d = detail_res["data"]
print(f"Order Number: {d['orderNumber']} | Status: {d['orderStatus']} | Total: ${d['totalAmount']}")
print(f"Customer: {d['customerId']}")
print(f"Items Count: {len(d['orderItems'])} | Addon: {d['orderItems'][0]['orderItemAddOns'][0]['addOnName']}")
assert d["orderNumber"] == order_number
assert d["orderItems"][0]["itemName"] == "Chicken Dum Biryani"
print("[OK] Order detail with full snapshot returned")

# ─────────────────────────────────────────────
# 8. GET /sales/today
# ─────────────────────────────────────────────
print("\n--- 8. Today's Sales Summary ---")
sales_today_res = get(f"{base_url}/api/dashboard/{restaurant_id}/sales/today", token)
st = sales_today_res["data"]
print(f"Total Orders: {st['totalOrders']} | Revenue: ${st['totalRevenue']} | Completed: {st['completedOrders']} | Cancelled: {st['cancelledOrders']}")
assert st["totalOrders"] >= 1
print("[OK] Today's sales summary returned")

# ─────────────────────────────────────────────
# 9. GET /sales (date range)
# ─────────────────────────────────────────────
print("\n--- 9. Sales Report (last 7 days) ---")
from_date = "2026-07-06"
to_date = "2026-07-13"
range_res = get(f"{base_url}/api/dashboard/{restaurant_id}/sales?fromDate={from_date}&toDate={to_date}", token)
sr = range_res["data"]
print(f"Range [{sr['fromDate'][:10]} -> {sr['toDate'][:10]}]: Orders={sr['totalOrders']}, Revenue=${sr['totalRevenue']}")
print("[OK] Sales range report returned")

# ─────────────────────────────────────────────
# 10. PUT /availability — close restaurant
# ─────────────────────────────────────────────
print("\n--- 10. Close Restaurant ---")
close_res = put(f"{base_url}/api/dashboard/{restaurant_id}/availability",
                {"isOpen": False, "closedMessage": "Closed for integration testing"}, token)
assert close_res["data"]["isOpen"] == False
assert close_res["data"]["closedMessage"] == "Closed for integration testing"
print("[OK] Restaurant closed successfully")

# ─────────────────────────────────────────────
# 11. Checkout blocked when closed
# ─────────────────────────────────────────────
print("\n--- 11. Checkout Blocked When Restaurant is Closed ---")
unique_email2 = f"closed.test.{int(time.time())}@example.com"
cust2_res = post(f"{base_url}/api/customer", {
    "restaurantId": restaurant_id, "firstName": "Closed", "lastName": "Tester",
    "phoneNumber": "555-000-0000", "email": unique_email2
})
customer2_id = cust2_res["data"]["id"]
post(f"{base_url}/api/cart/items", {
    "customerId": customer2_id, "menuItemId": biryani_id, "quantity": 1,
    "spiceLevelId": medium_id, "addOnIds": [], "specialInstructions": ""
})
try:
    post(f"{base_url}/api/orders/checkout", {
        "customerId": customer2_id, "paymentMethod": "Card"
    })
    print("FAILED: Checkout should have been blocked!")
except urllib.error.HTTPError as e:
    err = json.loads(e.read().decode('utf-8'))
    msg = err.get("errors", [""])[0]
    print(f"[OK] Checkout blocked (HTTP {e.code}): {msg}")
    assert "closed" in msg.lower() or "integration testing" in msg.lower()

# ─────────────────────────────────────────────
# 12. PUT /availability — reopen restaurant
# ─────────────────────────────────────────────
print("\n--- 12. Reopen Restaurant ---")
open_res = put(f"{base_url}/api/dashboard/{restaurant_id}/availability",
               {"isOpen": True, "closedMessage": None}, token)
assert open_res["data"]["isOpen"] == True
assert open_res["data"]["closedMessage"] is None
print("[OK] Restaurant reopened successfully")

# ─────────────────────────────────────────────
# 13. Dashboard update order status via dashboard endpoint
# ─────────────────────────────────────────────
print("\n--- 13. Dashboard Order Status Update (New -> Accepted) ---")
status_res = put(f"{base_url}/api/dashboard/{restaurant_id}/orders/{order_id}/status",
                 {"status": "Accepted"}, token)
assert status_res["data"]["orderStatus"] == "Accepted"
print("[OK] Order transitioned to Accepted via dashboard endpoint")

# ─────────────────────────────────────────────
# 14. Verify summary reflects updated counts
# ─────────────────────────────────────────────
print("\n--- 14. Verify Summary Counts Updated After Status Change ---")
summary2 = get(f"{base_url}/api/dashboard/{restaurant_id}/summary", token)
s2 = summary2["data"]
print(f"New: {s2['newOrdersCount']} | Accepted: {s2['acceptedOrdersCount']}")
assert s2["acceptedOrdersCount"] >= 1
print("[OK] Summary counts updated correctly")

# ─────────────────────────────────────────────
# 15. Unauthorized access — another restaurant's dashboard returns 403
# ─────────────────────────────────────────────
print("\n--- 15. Unauthorized Access — Different Restaurant Returns 403 ---")
fake_restaurant_id = "aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"
ok, code = expect_403(f"{base_url}/api/dashboard/{fake_restaurant_id}/summary", token)
print(f"[OK] Access denied with HTTP {code}" if ok else f"FAILED: Expected 403, got {code}")
assert ok and code == 403

print("\n==========================================")
print("   DASHBOARD INTEGRATION TESTS PASSED [PASS]")
print("==========================================")
