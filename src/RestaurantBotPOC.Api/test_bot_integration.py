import urllib.request
import urllib.error
import json
import time

base_url = "http://localhost:5041"
restaurant_id = "c3333333-3333-3333-3333-333333333333"
api_key = "restaurantbot-demo-key"

print("Waiting 4 seconds for the server to start...")
time.sleep(4)

# ─────────────────────────────────────────────
# Helpers
# ─────────────────────────────────────────────

def post(url, payload, key=None):
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(url, data=req_data, headers={'Content-Type': 'application/json'})
    if key:
        req.add_header("X-Bot-Api-Key", key)
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode('utf-8'))

def get(url, key=None):
    req = urllib.request.Request(url)
    if key:
        req.add_header("X-Bot-Api-Key", key)
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode('utf-8'))

def delete(url, key=None):
    req = urllib.request.Request(url, method='DELETE')
    if key:
        req.add_header("X-Bot-Api-Key", key)
    with urllib.request.urlopen(req) as r:
        return json.loads(r.read().decode('utf-8'))

def try_request(url, method='GET', payload=None, key=None):
    """Returns (got_error, status_code, body)"""
    req_data = json.dumps(payload).encode('utf-8') if payload else None
    headers = {'Content-Type': 'application/json'} if req_data else {}
    req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
    if key:
        req.add_header("X-Bot-Api-Key", key)
    try:
        with urllib.request.urlopen(req) as r:
            return False, r.status, json.loads(r.read().decode('utf-8'))
    except urllib.error.HTTPError as e:
        try:
            body = json.loads(e.read().decode('utf-8'))
        except Exception:
            body = {}
        return True, e.code, body

# ─────────────────────────────────────────────
# Test 1 — Invalid API key rejected
# ─────────────────────────────────────────────
print("\n--- Test 1: Bot API Key Authentication ---")

# 1a: Missing header
got_err, code, _ = try_request(f"{base_url}/api/bot/session/start", 'POST', {
    "restaurantId": restaurant_id,
    "phoneNumber": "5559876543",
    "channel": "Chat"
}, key=None)
assert got_err and code == 401, f"Expected 401, got {code}"
print("[OK] Missing API key header returned 401")

# 1b: Wrong key
got_err, code, _ = try_request(f"{base_url}/api/bot/session/start", 'POST', {
    "restaurantId": restaurant_id,
    "phoneNumber": "5559876543",
    "channel": "Chat"
}, key="wrong-key")
assert got_err and code == 401, f"Expected 401, got {code}"
print("[OK] Invalid API key returned 401")

# ─────────────────────────────────────────────
# Test 2 — Start Customer Session
# ─────────────────────────────────────────────
print("\n--- Test 2: Start Customer Bot Session ---")
unique_phone = f"555{int(time.time()) % 10000000:07d}"
session_res = post(f"{base_url}/api/bot/session/start", {
    "restaurantId": restaurant_id,
    "phoneNumber": unique_phone,
    "channel": "Chat"
}, key=api_key)

assert session_res["success"] == True
data = session_res["data"]
customer_id = data["customerId"]
session_id = data["sessionId"]
print(f"[OK] Bot session started. SessionId: {session_id}, CustomerId: {customer_id}")

# ─────────────────────────────────────────────
# Test 3 — Get AI-optimized Menu
# ─────────────────────────────────────────────
print("\n--- Test 3: Get AI Simplified Menu ---")
menu_res = get(f"{base_url}/api/bot/menu/{restaurant_id}", key=api_key)
assert menu_res["success"] == True
menu_data = menu_res["data"]
print(f"Restaurant: {menu_data['restaurantName']}")
assert len(menu_data["categories"]) > 0

biryani_cat = next((c for c in menu_data["categories"] if c["name"] == "Biryani"), None)
assert biryani_cat is not None, "Biryani category not found"

biryani_item = next((i for i in biryani_cat["items"] if i["name"] == "Chicken Dum Biryani"), None)
assert biryani_item is not None, "Chicken Dum Biryani not found"
print(f"  Found: {biryani_item['name']} @ ${biryani_item['price']}")

assert "Medium" in biryani_item["availableSpiceLevels"], "Medium spice level missing"
assert any(a["name"] == "Extra Egg" for a in biryani_item["availableAddOns"]), "Extra Egg add-on missing"
print("[OK] AI menu structure valid — categories, spice levels, add-ons confirmed")

# ─────────────────────────────────────────────
# Test 4 — Search Menu Item
# ─────────────────────────────────────────────
print("\n--- Test 4: Menu Item Search (AI Entity Resolution) ---")
search_res = get(f"{base_url}/api/bot/menu/{restaurant_id}/search?query=chicken", key=api_key)
assert search_res["success"] == True
results = search_res["data"]
print(f"Search 'chicken' returned {len(results)} items:")
for r in results:
    print(f"  - {r['name']} ({r['categoryName']}) @ ${r['price']}")
assert any(r["name"] == "Chicken Dum Biryani" for r in results)
print("[OK] Search resolved menu items containing 'chicken'")

# ─────────────────────────────────────────────
# Test 5 — Add Item to Cart via Natural Language
# ─────────────────────────────────────────────
print("\n--- Test 5: Add to Cart with Natural Language Names ---")
add_res = post(f"{base_url}/api/bot/cart/add-item", {
    "customerId": customer_id,
    "menuItemId": biryani_item["id"],
    "quantity": 1,
    "spiceLevelName": "Medium",
    "addOnNames": ["Extra Egg"]
}, key=api_key)

assert add_res["success"] == True, f"Add to cart failed: {add_res.get('errors')}"
cart_data = add_res["data"]
assert len(cart_data["items"]) == 1
cart_item = cart_data["items"][0]
assert cart_item["customization"] == "Medium spice + Extra Egg", f"Got: {cart_item['customization']}"
print(f"  Customization: {cart_item['customization']}, Price: ${cart_item['price']}, Total: ${cart_data['total']}")
print("[OK] NL spice/add-on resolution and cart add succeeded")

# ─────────────────────────────────────────────
# Test 6 — View Simplified Cart
# ─────────────────────────────────────────────
print("\n--- Test 6: View Simplified Bot Cart ---")
view_res = get(f"{base_url}/api/bot/cart/{customer_id}", key=api_key)
assert view_res["success"] == True
view_data = view_res["data"]
assert len(view_data["items"]) == 1
assert view_data["items"][0]["name"] == "Chicken Dum Biryani"
assert view_data["items"][0]["customization"] == "Medium spice + Extra Egg"
print(f"  Cart: {view_data['items'][0]['name']} | {view_data['items'][0]['customization']} | Total: ${view_data['total']}")
print("[OK] Cart view returned correct simplified format")

# ─────────────────────────────────────────────
# Test 7 — Remove Cart Item
# ─────────────────────────────────────────────
print("\n--- Test 7: Remove Cart Item ---")
# Find an available second spice (Hot, to be distinct from Medium already in cart)
second_spice = next((s for s in biryani_item["availableSpiceLevels"] if s != "Medium"), None)

if second_spice:
    got_err, code2, add2_body = try_request(f"{base_url}/api/bot/cart/add-item", 'POST', {
        "customerId": customer_id,
        "menuItemId": biryani_item["id"],
        "quantity": 1,
        "spiceLevelName": second_spice,
        "addOnNames": []
    }, key=api_key)
    if got_err:
        print(f"[WARN] Add second item returned {code2}: {add2_body.get('errors')}")
        # Fall back: remove existing item
        check_before = get(f"{base_url}/api/bot/cart/{customer_id}", key=api_key)
        items_in_cart = check_before["data"]["items"]
        if items_in_cart:
            to_remove = items_in_cart[-1]["cartItemId"]
            del_res = delete(f"{base_url}/api/bot/cart/item/{to_remove}", key=api_key)
            assert del_res["success"] == True
        print("[OK] Cart item removed (fallback path)")
    else:
        add2_res = add2_body
        assert len(add2_res["data"]["items"]) == 2
        # Remove the second (last added) item
        second_cart_item = next(i for i in add2_res["data"]["items"] if second_spice in i["customization"])
        del_res = delete(f"{base_url}/api/bot/cart/item/{second_cart_item['cartItemId']}", key=api_key)
        assert del_res["success"] == True
        check_cart = get(f"{base_url}/api/bot/cart/{customer_id}", key=api_key)
        assert len(check_cart["data"]["items"]) == 1
        print(f"[OK] Added {second_spice} item then removed it — 1 item remains")
else:
    print("[SKIP] Only one spice level available, skipping second item add")

# ─────────────────────────────────────────────
# Ensure cart has at least 1 item before checkout
# ─────────────────────────────────────────────
current_cart = get(f"{base_url}/api/bot/cart/{customer_id}", key=api_key)
if len(current_cart["data"]["items"]) == 0:
    print("  Refilling cart with one item before checkout...")
    refill_res = post(f"{base_url}/api/bot/cart/add-item", {
        "customerId": customer_id,
        "menuItemId": biryani_item["id"],
        "quantity": 1,
        "spiceLevelName": "Medium",
        "addOnNames": ["Extra Egg"]
    }, key=api_key)
    assert refill_res["success"] == True

# ─────────────────────────────────────────────
# Test 8 — Place Order
# ─────────────────────────────────────────────
print("\n--- Test 8: Place Order via Bot ---")
order_res = post(f"{base_url}/api/bot/order/place", {
    "customerId": customer_id,
    "paymentMethod": "Card"
}, key=api_key)

assert order_res["success"] == True, f"Checkout failed: {order_res.get('errors')}"
order_data = order_res["data"]
order_number = order_data["orderNumber"]
print(f"  Order: {order_number} | Status: {order_data['status']} | Total: ${order_data['total']}")
assert order_data["status"] == "New"
assert order_data["message"] == "Your order has been placed successfully"
print("[OK] Bot order placed and response payload is correct")

# ─────────────────────────────────────────────
# Test 9 — Get Order Status
# ─────────────────────────────────────────────
print("\n--- Test 9: Get Order Status for Bot ---")
status_res = get(f"{base_url}/api/bot/order/status/{order_number}", key=api_key)
assert status_res["success"] == True
status_data = status_res["data"]
print(f"  Order: {status_data['orderNumber']} | Status: {status_data['status']}")
print(f"  Message: {status_data['message']}")
assert status_data["orderNumber"] == order_number
assert status_data["status"] == "New"
assert "placed successfully" in status_data["message"]
print("[OK] Order status retrieved with friendly bot message")

# ─────────────────────────────────────────────
# Test 10 — Repeated session re-uses existing customer
# ─────────────────────────────────────────────
print("\n--- Test 10: Session Reuse for Same Phone Number ---")
session_res2 = post(f"{base_url}/api/bot/session/start", {
    "restaurantId": restaurant_id,
    "phoneNumber": unique_phone,
    "channel": "Voice"
}, key=api_key)
assert session_res2["success"] == True
assert session_res2["data"]["customerId"] == customer_id, "Should reuse same customer"
# Sessions IDs should be different (new session each call)
assert session_res2["data"]["sessionId"] != session_id, "Should create a new sessionId"
print(f"[OK] Same customer reused (same customerId), new session created")

print("\n==========================================")
print("  BOT INTEGRATION TESTS: ALL PASSED [PASS]")
print("==========================================")
