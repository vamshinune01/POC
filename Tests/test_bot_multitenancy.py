import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, api_key, restaurant_id, menu_item_id):
    passed = 0
    failed = 0
    results = []

    def request(url, method, payload=None, key=None):
        req_data = json.dumps(payload).encode('utf-8') if payload else None
        headers = {'Content-Type': 'application/json'}
        req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
        if key:
            req.add_header("X-Bot-Api-Key", key)
        try:
            with urllib.request.urlopen(req) as r:
                return True, r.status, json.loads(r.read().decode('utf-8'))
        except urllib.error.HTTPError as e:
            try:
                body = json.loads(e.read().decode('utf-8'))
            except Exception:
                body = {}
            return False, e.code, body
        except Exception as e:
            return False, 500, {"errors": [str(e)]}

    # Test 1: Start Session with Dialed Phone Number mapping
    success, code, body = request(
        f"{base_url}/api/bot/session/start", "POST",
        {"dialedPhoneNumber": "+14045551111", "phoneNumber": "5550001111", "channel": "Voice"},
        key=api_key
    )
    if success and code == 200 and body["data"]["restaurantId"] == restaurant_id:
        passed += 1
        results.append(("Test 1: Start Session via phone mapping", True, None))
        customer_id = body["data"]["customerId"]
    else:
        failed += 1
        results.append(("Test 1: Start Session via phone mapping", False, f"Code: {code}, Body: {body}"))
        customer_id = None

    # Test 2: Start Session with invalid phone mapping
    success, code, body = request(
        f"{base_url}/api/bot/session/start", "POST",
        {"dialedPhoneNumber": "+18880000000", "phoneNumber": "5550001111", "channel": "Voice"},
        key=api_key
    )
    if not success and code == 400 and "mapping" in body.get("message", "").lower():
        passed += 1
        results.append(("Test 2: Reject invalid phone mapping", True, None))
    else:
        failed += 1
        results.append(("Test 2: Reject invalid phone mapping", False, f"Expected 400 mapping error, got {code}: {body}"))

    # Test 3: Get Restaurant Details (Dialogue 9 FAQ)
    success, code, body = request(
        f"{base_url}/api/bot/restaurant/{restaurant_id}", "GET",
        key=api_key
    )
    if success and code == 200 and body["data"]["name"] == "Demo Indian Kitchen":
        passed += 1
        results.append(("Test 3: Get Restaurant Details", True, None))
    else:
        failed += 1
        results.append(("Test 3: Get Restaurant Details", False, f"Code: {code}, Body: {body}"))

    # Test 4: Update Cart Item Quantity and Clear Cart
    if customer_id:
        # Add item to cart first
        success, code, body = request(
            f"{base_url}/api/bot/cart/add-item", "POST",
            {
                "customerId": customer_id,
                "menuItemId": menu_item_id,
                "quantity": 1,
                "spiceLevelName": "Medium",
                "addOnNames": []
            },
            key=api_key
        )
        if success and code == 200:
            cart_item_id = body["data"]["items"][0]["cartItemId"]
            
            # Update quantity to 3
            success, code, body = request(
                f"{base_url}/api/bot/cart/item/{cart_item_id}", "PUT",
                3,  # integer quantity sent as body
                key=api_key
            )
            if success and code == 200 and body["data"]["items"][0]["quantity"] == 3:
                passed += 1
                results.append(("Test 4a: Update Cart Item Quantity", True, None))
            else:
                failed += 1
                results.append(("Test 4a: Update Cart Item Quantity", False, f"Code: {code}, Body: {body}"))
                
            # Clear Cart
            success, code, body = request(
                f"{base_url}/api/bot/cart/{customer_id}/clear", "DELETE",
                key=api_key
            )
            if success and code == 200 and body["data"] is True:
                passed += 1
                results.append(("Test 4b: Clear Cart", True, None))
            else:
                failed += 1
                results.append(("Test 4b: Clear Cart", False, f"Code: {code}, Body: {body}"))
        else:
            failed += 2
            results.append(("Test 4: Cart Setup", False, "Could not add item to cart to test update/clear."))
    else:
        failed += 2
        results.append(("Test 4: Cart Setup", False, "Skipped due to no customer_id"))

    return passed, failed, results
