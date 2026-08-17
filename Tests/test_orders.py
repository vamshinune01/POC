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

    unique_email = f"order.test_{int(time.time())}@example.com"
    customer_id = None
    order_id = None

    # Prerequisites: create customer, verify phone via OTP, then add item to cart - cart/order
    # endpoints now require a currently-verified OTP session for the target customer's real
    # phone number (production hardening: closes an IDOR where any caller could act on another
    # customer's resources just by knowing their GUID), so verification must happen before the
    # cart is touched at all, not just before checkout.
    success, _, body = request(
        f"{base_url}/api/customer", "POST",
        {"tenantId": tenant_id, "firstName": "John", "lastName": "Doe", "phoneNumber": "5551112222", "email": unique_email}
    )
    if success:
        customer_id = body["data"]["id"]
        request(f"{base_url}/api/customer/otp/send", "POST", {"phoneNumber": "5551112222", "tenantId": tenant_id})
        request(f"{base_url}/api/customer/otp/verify", "POST", {"phoneNumber": "5551112222", "tenantId": tenant_id, "otpCode": "123456"})
        request(
            f"{base_url}/api/cart/items", "POST",
            {"restaurantCustomerId": customer_id, "menuItemId": menu_item_id, "quantity": 1, "spiceLevelId": spice_level_id, "addOnIds": [addon_id]}
        )

    # 1. Checkout (POST)
    if customer_id:
        success, code, body = request(
            f"{base_url}/api/orders/checkout", "POST",
            {
                "restaurantCustomerId": customer_id,
                "paymentMethod": "Card",
                "customerNotes": "No onions",
                "cardNumber": "1234567812345678",
                "expiryDate": "12/28",
                "cvv": "123"
            }
        )
        if success and code == 201:
            order_id = body["data"]["orderId"]
            passed += 1
            results.append(("Checkout Cart", True, None))
        else:
            failed += 1
            results.append(("Checkout Cart", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Checkout Cart", False, "Skipped"))

    # 2. Get Order Details (GET)
    if order_id:
        success, code, body = request(f"{base_url}/api/orders/{order_id}", "GET")
        if success and code == 200 and body["data"]["id"] == order_id:
            passed += 1
            results.append(("Get Order Detail", True, None))
        else:
            failed += 1
            results.append(("Get Order Detail", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Get Order Detail", False, "Skipped"))

    # 3. Get Customer Order History (GET)
    if customer_id:
        success, code, body = request(f"{base_url}/api/customer/{customer_id}/orders", "GET")
        if success and code == 200 and len(body["data"]) > 0:
            passed += 1
            results.append(("Get Order History", True, None))
        else:
            failed += 1
            results.append(("Get Order History", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Get Order History", False, "Skipped"))

    # 4. Negative: Invalid payment method (e.g. Bitcoin)
    if customer_id:
        # Create a new customer and add to cart first
        email2 = f"order.test.fail_{int(time.time())}@example.com"
        _, _, body2 = request(
            f"{base_url}/api/customer", "POST",
            {"tenantId": tenant_id, "firstName": "Fail", "lastName": "Test", "phoneNumber": "5551112222", "email": email2}
        )
        cust2_id = body2["data"]["id"]
        request(f"{base_url}/api/cart/items", "POST", {"restaurantCustomerId": cust2_id, "menuItemId": menu_item_id, "quantity": 1})
        
        success, code, body = request(
            f"{base_url}/api/orders/checkout", "POST",
            {"restaurantCustomerId": cust2_id, "paymentMethod": "Bitcoin"}
        )
        if not success and code == 400:
            passed += 1
            results.append(("Invalid payment method rejected", True, None))
        else:
            failed += 1
            results.append(("Invalid payment method rejected", False, f"Expected 400, got {code} {body}"))
    else:
        failed += 1
        results.append(("Invalid payment method rejected", False, "Skipped"))

    # 5. Negative: Checkout empty cart (should fail)
    if customer_id:
        # Create customer with no cart items
        email3 = f"order.test.empty_{int(time.time())}@example.com"
        _, _, body3 = request(
            f"{base_url}/api/customer", "POST",
            {"tenantId": tenant_id, "firstName": "Empty", "lastName": "Test", "phoneNumber": "5551112222", "email": email3}
        )
        cust3_id = body3["data"]["id"]
        success, code, body = request(
            f"{base_url}/api/orders/checkout", "POST",
            {"restaurantCustomerId": cust3_id, "paymentMethod": "Card"}
        )
        if not success and code == 400:
            passed += 1
            results.append(("Empty cart checkout rejected", True, None))
        else:
            failed += 1
            results.append(("Empty cart checkout rejected", False, f"Expected 400, got {code} {body}"))
    else:
        failed += 1
        results.append(("Empty cart checkout rejected", False, "Skipped"))

    return passed, failed, results
