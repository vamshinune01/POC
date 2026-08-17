import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, tenant_id, menu_item_id, spice_level_id, addon_id):
    passed = 0
    failed = 0
    results = []

    def request(url, method, payload=None):
        req_data = json.dumps(payload).encode('utf-8') if payload else None
        headers = {'Content-Type': 'application/json'}
        req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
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

    unique_email = f"alice.brown_{int(time.time())}@example.com"
    customer_id = None
    cart_item_id = None

    # 1. Create Customer
    success, code, body = request(
        f"{base_url}/api/customer", "POST",
        {
            "tenantId": tenant_id,
            "firstName": "Alice",
            "lastName": "Brown",
            "phoneNumber": "5551234567",
            "email": unique_email
        }
    )
    if success and code == 201:
        customer_id = body["data"]["id"]
        passed += 1
        results.append(("Create Customer", True, None))
    else:
        failed += 1
        results.append(("Create Customer", False, f"Code: {code}"))

    # 1.5 Verify OTP for this customer's phone - guest cart/order/profile endpoints now require
    # a currently-verified OTP session for the target customer's real phone number (production
    # hardening: closes an IDOR where any caller could act on another customer's resources just
    # by knowing their GUID). Uses the test-only bypass code, gated behind
    # OtpSettings:AllowTestBypassCode (enabled in appsettings.Development.json).
    request(
        f"{base_url}/api/customer/otp/verify", "POST",
        {"phoneNumber": "5551234567", "tenantId": tenant_id, "otpCode": "123456"}
    )

    # 2. Get Customer by ID
    if customer_id:
        success, code, body = request(f"{base_url}/api/customer/{customer_id}", "GET")
        if success and code == 200 and body["data"]["email"] == unique_email:
            passed += 1
            results.append(("Get Customer Details", True, None))
        else:
            failed += 1
            results.append(("Get Customer Details", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Get Customer Details", False, "Skipped"))

    # 3. Get Customer Menu
    success, code, body = request(f"{base_url}/api/customer/menu?tenantId={tenant_id}", "GET")
    if success and code == 200:
        passed += 1
        results.append(("Get Customer Menu", True, None))
    else:
        failed += 1
        results.append(("Get Customer Menu", False, f"Code: {code}"))

    # 4. Add to Cart (Positive)
    if customer_id:
        success, code, body = request(
            f"{base_url}/api/cart/items", "POST",
            {
                "restaurantCustomerId": customer_id,
                "menuItemId": menu_item_id,
                "quantity": 1,
                "spiceLevelId": spice_level_id,
                "addOnIds": [addon_id]
            }
        )
        if success and code == 200:
            cart_item_id = body["data"]["items"][0]["id"]
            passed += 1
            results.append(("Add to Cart", True, None))
        else:
            failed += 1
            results.append(("Add to Cart", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Add to Cart", False, "Skipped"))

    # 5. Get Customer Cart
    if customer_id:
        success, code, body = request(f"{base_url}/api/cart/{customer_id}", "GET")
        if success and code == 200 and len(body["data"]["items"]) > 0:
            passed += 1
            results.append(("Get Customer Cart", True, None))
        else:
            failed += 1
            results.append(("Get Customer Cart", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Get Customer Cart", False, "Skipped"))

    # 6. Update Cart Item
    if cart_item_id:
        success, code, body = request(
            f"{base_url}/api/cart/items/{cart_item_id}", "PUT",
            {
                "quantity": 2,
                "spiceLevelId": spice_level_id,
                "addOnIds": [addon_id]
            }
        )
        if success and code == 200 and body["data"]["items"][0]["quantity"] == 2:
            passed += 1
            results.append(("Update Cart Item", True, None))
        else:
            failed += 1
            results.append(("Update Cart Item", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Update Cart Item", False, "Skipped"))

    # 7. Remove Cart Item
    if cart_item_id:
        success, code, body = request(f"{base_url}/api/cart/items/{cart_item_id}", "DELETE")
        if success and code == 200 and body["data"] is True:
            passed += 1
            results.append(("Remove Cart Item", True, None))
        else:
            failed += 1
            results.append(("Remove Cart Item", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Remove Cart Item", False, "Skipped"))

    # 8. Clear Cart
    if customer_id:
        # add again to clear
        request(
            f"{base_url}/api/cart/items", "POST",
            {"restaurantCustomerId": customer_id, "menuItemId": menu_item_id, "quantity": 1}
        )
        success, code, body = request(f"{base_url}/api/cart/{customer_id}", "DELETE")
        if success and code == 200 and body["data"] is True:
            passed += 1
            results.append(("Clear Cart", True, None))
        else:
            failed += 1
            results.append(("Clear Cart", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Clear Cart", False, "Skipped"))

    # 9. Negative: Add to cart with invalid MenuItemId
    if customer_id:
        success, code, body = request(
            f"{base_url}/api/cart/items", "POST",
            {
                "restaurantCustomerId": customer_id,
                "menuItemId": "00000000-0000-0000-0000-000000000000",
                "quantity": 1
            }
        )
        if not success and code == 400:
            passed += 1
            results.append(("Invalid menu item rejected", True, None))
        else:
            failed += 1
            results.append(("Invalid menu item rejected", False, f"Expected 400, got {code}"))
    else:
        failed += 1
        results.append(("Invalid menu item rejected", False, "Skipped"))

    # 10. Negative: Add to cart with zero quantity
    if customer_id:
        success, code, body = request(
            f"{base_url}/api/cart/items", "POST",
            {
                "restaurantCustomerId": customer_id,
                "menuItemId": menu_item_id,
                "quantity": 0
            }
        )
        if not success and code == 400:
            passed += 1
            results.append(("Quantity zero rejected", True, None))
        else:
            failed += 1
            results.append(("Quantity zero rejected", False, f"Expected 400, got {code}"))
    else:
        failed += 1
        results.append(("Quantity zero rejected", False, "Skipped"))

    return passed, failed, results
