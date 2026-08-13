import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, token, tenant_id, menu_item_id):
    passed = 0
    failed = 0
    results = []

    def request(url, method, payload=None):
        req_data = json.dumps(payload).encode('utf-8') if payload else None
        headers = {'Content-Type': 'application/json', 'Authorization': f"Bearer {token}"}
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

    order_id = None

    # Prerequisites: create a customer, add to cart, and checkout to ensure there is at least one active order
    unique_email = f"dash.order_{int(time.time())}@example.com"
    req_data = {"tenantId": tenant_id, "firstName": "Dash", "lastName": "User", "phoneNumber": "5551234567", "email": unique_email}
    req = urllib.request.Request(f"{base_url}/api/customer", data=json.dumps(req_data).encode('utf-8'), method="POST", headers={'Content-Type': 'application/json'})
    try:
        with urllib.request.urlopen(req) as r:
            cust_res = json.loads(r.read().decode('utf-8'))
            cust_id = cust_res["data"]["id"]
            # Add to cart
            cart_data = {"restaurantCustomerId": cust_id, "menuItemId": menu_item_id, "quantity": 1}
            req_cart = urllib.request.Request(f"{base_url}/api/cart/items", data=json.dumps(cart_data).encode('utf-8'), method="POST", headers={'Content-Type': 'application/json'})
            with urllib.request.urlopen(req_cart):
                pass
            # Verify customer phone via OTP
            req_otp_send = urllib.request.Request(f"{base_url}/api/customer/otp/send", data=json.dumps({"phoneNumber": "5551234567", "tenantId": tenant_id}).encode('utf-8'), method="POST", headers={'Content-Type': 'application/json'})
            with urllib.request.urlopen(req_otp_send):
                pass
            req_otp_verify = urllib.request.Request(f"{base_url}/api/customer/otp/verify", data=json.dumps({"phoneNumber": "5551234567", "tenantId": tenant_id, "otpCode": "123456"}).encode('utf-8'), method="POST", headers={'Content-Type': 'application/json'})
            with urllib.request.urlopen(req_otp_verify):
                pass

            # Checkout
            checkout_data = {
                "restaurantCustomerId": cust_id,
                "paymentMethod": "Card",
                "cardNumber": "1234567812345678",
                "expiryDate": "12/28",
                "cvv": "123"
            }
            req_check = urllib.request.Request(f"{base_url}/api/orders/checkout", data=json.dumps(checkout_data).encode('utf-8'), method="POST", headers={'Content-Type': 'application/json'})
            with urllib.request.urlopen(req_check) as check_r:
                check_res = json.loads(check_r.read().decode('utf-8'))
                order_id = check_res["data"]["orderId"]
    except Exception as e:
        print(f"Dashboard prereqs setup failed: {e}")

    # 1. Summary (GET)
    success, code, body = request(f"{base_url}/api/dashboard/{tenant_id}/summary", "GET")
    if success and code == 200:
        passed += 1
        results.append(("Get Summary", True, None))
    else:
        failed += 1
        results.append(("Get Summary", False, f"Code: {code}"))

    # 2. Live Order Queue (GET)
    success, code, body = request(f"{base_url}/api/dashboard/{tenant_id}/orders?status=New", "GET")
    if success and code == 200:
        passed += 1
        results.append(("Get Live Order Queue", True, None))
    else:
        failed += 1
        results.append(("Get Live Order Queue", False, f"Code: {code}"))

    # 3. Single Order Detail (GET)
    if order_id:
        success, code, body = request(f"{base_url}/api/dashboard/{tenant_id}/orders/{order_id}", "GET")
        if success and code == 200 and body["data"]["id"] == order_id:
            passed += 1
            results.append(("Get Dashboard Order Detail", True, None))
        else:
            failed += 1
            results.append(("Get Dashboard Order Detail", False, f"Code: {code}"))
    else:
        failed += 1
        results.append(("Get Dashboard Order Detail", False, "Skipped"))

    # 4. Update Order Status (PUT)
    if order_id:
        success, code, body = request(
            f"{base_url}/api/dashboard/{tenant_id}/orders/{order_id}/status", "PUT",
            {"status": "Accepted", "notes": "Test accept"}
        )
        if success and code == 200:
            passed += 1
            results.append(("Update Order Status", True, None))
        else:
            failed += 1
            results.append(("Update Order Status", False, f"Code: {code} {body}"))
    else:
        failed += 1
        results.append(("Update Order Status", False, "Skipped"))

    # 5. Today's Sales Summary (GET)
    success, code, body = request(f"{base_url}/api/dashboard/{tenant_id}/sales/today", "GET")
    if success and code == 200:
        passed += 1
        results.append(("Get Today's Sales", True, None))
    else:
        failed += 1
        results.append(("Get Today's Sales", False, f"Code: {code}"))

    # 6. Sales Report Range (GET)
    success, code, body = request(f"{base_url}/api/dashboard/{tenant_id}/sales?from=2026-07-01&to=2026-07-31", "GET")
    if success and code == 200:
        passed += 1
        results.append(("Get Sales Report Range", True, None))
    else:
        failed += 1
        results.append(("Get Sales Report Range", False, f"Code: {code}"))

    # 7. Toggle Availability (PUT)
    success, code, body = request(
        f"{base_url}/api/dashboard/{tenant_id}/availability", "PUT",
        {"isOpen": True, "closedMessage": "Closed for maintenance"}
    )
    if success and code == 200 and body["data"]["isOpen"] is True:
        passed += 1
        results.append(("Toggle Availability", True, None))
    else:
        failed += 1
        results.append(("Toggle Availability", False, f"Code: {code}"))

    return passed, failed, results
