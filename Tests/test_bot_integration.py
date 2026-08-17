import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, api_key, tenant_id, menu_item_id):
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

    # api_key is the shared-gateway (IVR) bot credential (TenantId == null). Production hardening
    # now requires shared-gateway credentials to resolve tenant via dialedPhoneNumber only, not a
    # direct tenantId in the request body - closes a gap where any caller holding the shared key
    # could claim any tenant directly. "+14045551111" is the seeded phone mapping for this demo
    # tenant (DatabaseSeeder.cs).
    unique_phone = f"555{int(time.time()) % 10000000:07d}"
    customer_id = None
    session_id = None
    order_number = None

    # Test 1: API key missing
    success, code, body = request(
        f"{base_url}/api/bot/session/start", "POST",
        {"dialedPhoneNumber": "+14045551111", "phoneNumber": unique_phone, "channel": "Chat"},
        key=None
    )
    if not success and code == 401:
        passed += 1
        results.append(("Test 1: API key missing rejected", True, None))
    else:
        failed += 1
        results.append(("Test 1: API key missing rejected", False, f"Expected 401, got {code}"))

    # Test 2: Invalid API key
    success, code, body = request(
        f"{base_url}/api/bot/session/start", "POST",
        {"dialedPhoneNumber": "+14045551111", "phoneNumber": unique_phone, "channel": "Chat"},
        key="invalid-key"
    )
    if not success and code == 401:
        passed += 1
        results.append(("Test 2: Invalid API key rejected", True, None))
    else:
        failed += 1
        results.append(("Test 2: Invalid API key rejected", False, f"Expected 401, got {code}"))

    # Test 3: Start Session
    success, code, body = request(
        f"{base_url}/api/bot/session/start", "POST",
        {"dialedPhoneNumber": "+14045551111", "phoneNumber": unique_phone, "channel": "Chat"},
        key=api_key
    )
    if success and code == 200:
        customer_id = body["data"]["restaurantCustomerId"]
        session_id = body["data"]["sessionId"]
        passed += 1
        results.append(("Test 3: Start Session", True, None))
    else:
        failed += 1
        results.append(("Test 3: Start Session", False, f"Code: {code}"))

    # Test 4: Existing customer reuse
    if customer_id and session_id:
        success, code, body = request(
            f"{base_url}/api/bot/session/start", "POST",
            {"dialedPhoneNumber": "+14045551111", "phoneNumber": unique_phone, "channel": "Voice"},
            key=api_key
        )
        if success and code == 200 and body["data"]["restaurantCustomerId"] == customer_id and body["data"]["sessionId"] != session_id:
            passed += 1
            results.append(("Test 4: Existing customer reuse", True, None))
        else:
            failed += 1
            results.append(("Test 4: Existing customer reuse", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Test 4: Existing customer reuse", False, "Skipped"))

    # Test 5: Menu fetch
    success, code, body = request(f"{base_url}/api/bot/menu/{tenant_id}", "GET", key=api_key)
    if success and code == 200 and len(body["data"]["categories"]) > 0:
        passed += 1
        results.append(("Test 5: Menu fetch", True, None))
    else:
        failed += 1
        results.append(("Test 5: Menu fetch", False, f"Code: {code}"))

    # Test 6: Menu search
    success, code, body = request(f"{base_url}/api/bot/menu/{tenant_id}/search?query=chicken", "GET", key=api_key)
    if success and code == 200 and len(body["data"]) > 0:
        passed += 1
        results.append(("Test 6: Menu search", True, None))
    else:
        failed += 1
        results.append(("Test 6: Menu search", False, f"Code: {code}"))

    # Test 7: Add cart NLP names
    if customer_id:
        success, code, body = request(
            f"{base_url}/api/bot/cart/add-item", "POST",
            {
                "restaurantCustomerId": customer_id,
                "menuItemId": menu_item_id,
                "quantity": 1,
                "spiceLevelName": "Medium",
                "addOnNames": ["Extra Egg"]
            },
            key=api_key
        )
        if success and code == 200 and body["data"]["items"][0]["customization"] == "Medium spice + Extra Egg":
            passed += 1
            results.append(("Test 7: Add cart NLP names", True, None))
        else:
            failed += 1
            results.append(("Test 7: Add cart NLP names", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Test 7: Add cart NLP names", False, "Skipped"))

    # Test 8: Get cart
    if customer_id:
        success, code, body = request(f"{base_url}/api/bot/cart/{customer_id}", "GET", key=api_key)
        if success and code == 200 and len(body["data"]["items"]) > 0:
            passed += 1
            results.append(("Test 8: Get cart", True, None))
        else:
            failed += 1
            results.append(("Test 8: Get cart", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Test 8: Get cart", False, "Skipped"))

    # Test 9: Place order
    if customer_id:
        # Verify customer phone via OTP
        request(f"{base_url}/api/customer/otp/send", "POST", {"phoneNumber": unique_phone, "tenantId": tenant_id}, key=api_key)
        request(f"{base_url}/api/customer/otp/verify", "POST", {"phoneNumber": unique_phone, "tenantId": tenant_id, "otpCode": "123456"}, key=api_key)

        success, code, body = request(
            f"{base_url}/api/bot/order/place", "POST",
            {
                "restaurantCustomerId": customer_id,
                "paymentMethod": "Card"
            },
            key=api_key
        )
        if success and code == 200:
            order_number = body["data"]["orderNumber"]
            passed += 1
            results.append(("Test 9: Place order", True, None))
        else:
            failed += 1
            results.append(("Test 9: Place order", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Test 9: Place order", False, "Skipped"))

    # Test 10: Order status
    # A phone number is required here because each bot request is a fresh, unauthenticated scope -
    # tenant context from the earlier session/start call does not carry over, and an order number
    # alone is not a safe lookup key (order numbers are per-tenant sequences, not globally unique).
    if order_number:
        success, code, body = request(f"{base_url}/api/bot/order/status/{order_number}?phoneNumber={unique_phone}", "GET", key=api_key)
        if success and code == 200 and body["data"]["orderNumber"] == order_number:
            passed += 1
            results.append(("Test 10: Order status", True, None))
        else:
            failed += 1
            results.append(("Test 10: Order status", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Test 10: Order status", False, "Skipped"))

    return passed, failed, results
