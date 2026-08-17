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

    unique_email = f"otp.test_{int(time.time())}@example.com"
    customer_phone = "5558889999"
    customer_id = None

    # Step 0: Create Customer. Adding to cart is deferred until after Case 6 verifies this phone -
    # cart/order endpoints now require a currently-verified OTP session for the target customer's
    # real phone number (production hardening), so populating the cart before verification would
    # silently fail.
    success, _, body = request(
        f"{base_url}/api/customer", "POST",
        {"tenantId": tenant_id, "firstName": "Jane", "lastName": "Doe", "phoneNumber": customer_phone, "email": unique_email}
    )
    if success:
        customer_id = body["data"]["id"]

    if not customer_id:
        print("Failed to initialize customer for OTP testing.")
        return 0, 1, [("OTP init customer", False, "Failed to create test customer")]

    # Case 1: Send OTP - Positive
    success, code, body = request(
        f"{base_url}/api/customer/otp/send", "POST",
        {"phoneNumber": customer_phone, "tenantId": tenant_id}
    )
    if success and code == 200:
        passed += 1
        results.append(("Send OTP - Positive", True, None))
    else:
        failed += 1
        results.append(("Send OTP - Positive", False, f"Expected 200, got {code} {body}"))

    # Case 2: Send OTP - Negative (Invalid Phone Number)
    success, code, body = request(
        f"{base_url}/api/customer/otp/send", "POST",
        {"phoneNumber": "invalid-phone", "tenantId": tenant_id}
    )
    if not success and code == 400:
        passed += 1
        results.append(("Send OTP - Negative (Invalid Phone)", True, None))
    else:
        failed += 1
        results.append(("Send OTP - Negative (Invalid Phone)", False, f"Expected 400, got {code} {body}"))

    # Case 3: Verify OTP - Negative (Invalid Code Format)
    success, code, body = request(
        f"{base_url}/api/customer/otp/verify", "POST",
        {"phoneNumber": customer_phone, "tenantId": tenant_id, "otpCode": "123"}
    )
    if not success and code == 400:
        passed += 1
        results.append(("Verify OTP - Negative (Invalid Format)", True, None))
    else:
        failed += 1
        results.append(("Verify OTP - Negative (Invalid Format)", False, f"Expected 400, got {code} {body}"))

    # Case 4: Verify OTP - Negative (Incorrect Code)
    success, code, body = request(
        f"{base_url}/api/customer/otp/verify", "POST",
        {"phoneNumber": customer_phone, "tenantId": tenant_id, "otpCode": "999999"}
    )
    if not success and code == 400:
        passed += 1
        results.append(("Verify OTP - Negative (Wrong Code)", True, None))
    else:
        failed += 1
        results.append(("Verify OTP - Negative (Wrong Code)", False, f"Expected 400, got {code} {body}"))

    # Case 5: Checkout Cart - Negative (Not verified yet)
    # Using a different number to simulate unverified state
    unverified_email = f"otp.unver.test_{int(time.time())}@example.com"
    unverified_phone = "5559998888"
    success, _, body = request(
        f"{base_url}/api/customer", "POST",
        {"tenantId": tenant_id, "firstName": "Bob", "lastName": "Smith", "phoneNumber": unverified_phone, "email": unverified_email}
    )
    unver_cust_id = body["data"]["id"]

    # With cart/order endpoints now requiring OTP verification even to add an item, an unverified
    # customer's add-to-cart attempt itself is rejected - checking that here is a more direct
    # proof of "unverified phone blocked" than reaching checkout with an (unpopulated) cart.
    add_success, add_code, add_body = request(
        f"{base_url}/api/cart/items", "POST",
        {"restaurantCustomerId": unver_cust_id, "menuItemId": menu_item_id, "quantity": 1, "spiceLevelId": spice_level_id, "addOnIds": [addon_id]}
    )
    if not add_success and add_code == 400:
        passed += 1
        results.append(("Checkout Cart - Negative (Unverified Phone Blocked)", True, None))
    else:
        failed += 1
        results.append(("Checkout Cart - Negative (Unverified Phone Blocked)", False, f"Expected 400 on add-to-cart, got {add_code} {add_body}"))

    # Case 6: Verify OTP - Positive (Bypass Code)
    success, code, body = request(
        f"{base_url}/api/customer/otp/verify", "POST",
        {"phoneNumber": customer_phone, "tenantId": tenant_id, "otpCode": "123456"}
    )
    if success and code == 200:
        passed += 1
        results.append(("Verify OTP - Positive", True, None))
    else:
        failed += 1
        results.append(("Verify OTP - Positive", False, f"Expected 200, got {code} {body}"))

    # Now that customer_phone is verified, populate the cart before checkout.
    request(
        f"{base_url}/api/cart/items", "POST",
        {"restaurantCustomerId": customer_id, "menuItemId": menu_item_id, "quantity": 1, "spiceLevelId": spice_level_id, "addOnIds": [addon_id]}
    )

    # Case 7: Checkout Cart - Positive (Verified customer)
    success, code, body = request(
        f"{base_url}/api/orders/checkout", "POST",
        {
            "restaurantCustomerId": customer_id,
            "paymentMethod": "Card",
            "customerNotes": "Extra spicy",
            "cardNumber": "1234567812345678",
            "expiryDate": "09/27",
            "cvv": "456"
        }
    )
    if success and code == 201:
        passed += 1
        results.append(("Checkout Cart - Positive (Verified)", True, None))
    else:
        failed += 1
        results.append(("Checkout Cart - Positive (Verified)", False, f"Expected 201, got {code} {body}"))

    return passed, failed, results
