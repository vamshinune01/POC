import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, owner_token, admin_token, tenant_a_id, menu_item_id, spice_level_id, addon_id):
    passed = 0
    failed = 0
    results = []

    def request(url, method, payload=None, bearer_token=None):
        req_data = json.dumps(payload).encode('utf-8') if payload else None
        headers = {'Content-Type': 'application/json'}
        req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
        if bearer_token:
            req.add_header("Authorization", f"Bearer {bearer_token}")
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

    # Prerequisites: Create Customer A, verify OTP, add item, checkout to create Order A
    cust_a_phone = "5557771111"
    unique_email = f"issue.test_{int(time.time())}@example.com"
    customer_a_id = None
    order_a_id = None

    success, _, body = request(
        f"{base_url}/api/customer", "POST",
        {"tenantId": tenant_a_id, "firstName": "Alice", "lastName": "Smith", "phoneNumber": cust_a_phone, "email": unique_email}
    )
    if success:
        customer_a_id = body["data"]["id"]
        # Verify OTP before touching the cart - cart/order endpoints now require a currently-
        # verified OTP session for the target customer's real phone number.
        request(f"{base_url}/api/customer/otp/send", "POST", {"phoneNumber": cust_a_phone, "tenantId": tenant_a_id})
        request(f"{base_url}/api/customer/otp/verify", "POST", {"phoneNumber": cust_a_phone, "tenantId": tenant_a_id, "otpCode": "123456"})

        request(
            f"{base_url}/api/cart/items", "POST",
            {"restaurantCustomerId": customer_a_id, "menuItemId": menu_item_id, "quantity": 1, "spiceLevelId": spice_level_id, "addOnIds": [addon_id]}
        )

        # Checkout
        success, code, body = request(
            f"{base_url}/api/orders/checkout", "POST",
            {
                "restaurantCustomerId": customer_a_id,
                "paymentMethod": "Card",
                "customerNotes": "Testing issues",
                "cardNumber": "1234123412341234",
                "expiryDate": "12/28",
                "cvv": "123"
            }
        )
        if success and code == 201:
            order_a_id = body["data"]["orderId"]

    if not order_a_id:
        print("Failed to initialize Order A for Customer Issue testing.")
        return 0, 1, [("Order A Setup", False, "Failed to create Order A")]

    # Case 1: Report Issue - Negative (Wrong phone number)
    success, code, body = request(
        f"{base_url}/api/orders/issues", "POST",
        {
            "orderId": order_a_id,
            "phoneNumber": "5550000000",
            "description": "I got the wrong spices."
        }
    )
    if not success and code == 400:
        passed += 1
        results.append(("Report Issue - Negative (Wrong Phone)", True, None))
    else:
        failed += 1
        results.append(("Report Issue - Negative (Wrong Phone)", False, f"Expected 400, got {code} {body}"))

    # Case 2: Report Issue - Positive (Correct phone number)
    success, code, body = request(
        f"{base_url}/api/orders/issues", "POST",
        {
            "orderId": order_a_id,
            "phoneNumber": cust_a_phone,
            "description": "My soup was cold."
        }
    )
    if success and code == 200:
        passed += 1
        results.append(("Report Issue - Positive", True, None))
    else:
        failed += 1
        results.append(("Report Issue - Positive", False, f"Expected 200, got {code} {body}"))

    # Case 3: Owner A gets issues for Tenant A - Positive
    success, code, body = request(
        f"{base_url}/api/orders/issues?tenantId={tenant_a_id}", "GET", None, owner_token
    )
    issue_id = None
    if success and code == 200:
        issues_list = body["data"]
        # Find our reported issue in the list
        matched_issue = next((i for i in issues_list if i["orderId"] == order_a_id), None)
        if matched_issue:
            issue_id = matched_issue["id"]
            passed += 1
            results.append(("Owner A get issues - Positive", True, None))
        else:
            failed += 1
            results.append(("Owner A get issues - Positive", False, f"Reported issue not found in list: {body}"))
    else:
        failed += 1
        results.append(("Owner A get issues - Positive", False, f"Expected 200, got {code} {body}"))

    # Admin creates Tenant B
    tenant_b_name = f"Issue Isolation Tenant {int(time.time())}"
    success, code, body = request(
        f"{base_url}/api/tenants", "POST",
        {
            "name": tenant_b_name,
            "slug": tenant_b_name.lower().replace(' ', '-'),
            "description": "Tenant B for issue isolation",
            "phoneNumber": "555-444-5555",
            "email": "tenantb@issueiso.com",
            "city": "Austin",
            "state": "TX",
            "country": "USA",
            "taxPercentage": 8.05,
            "currency": "USD"
        },
        admin_token
    )
    tenant_b_id = body["data"]["id"]

    # Case 4: Owner A tries to fetch issues for Tenant B - Negative (403)
    success, code, body = request(
        f"{base_url}/api/orders/issues?tenantId={tenant_b_id}", "GET", None, owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A get Tenant B issues - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A get Tenant B issues - Negative", False, f"Expected 403, got {code} {body}"))

    # Case 5: Owner A tries to resolve issue of Tenant B - Negative (403)
    # Note: If we don't have an issue in Tenant B, we can use a random Guid or create one as admin.
    # We will test resolving our Tenant A issue but passing Tenant B ID, or resolving Tenant B's issue.
    # Owner A cannot resolve Tenant A's issue passing Tenant B's ID, or owner A trying to resolve anything on Tenant B.
    success, code, body = request(
        f"{base_url}/api/orders/issues/{issue_id}/resolve?tenantId={tenant_b_id}", "PUT", None, owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A resolve issue with Tenant B context - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A resolve issue with Tenant B context - Negative", False, f"Expected 403, got {code} {body}"))

    # Case 6: Owner A resolves issue for Tenant A - Positive
    if issue_id:
        success, code, body = request(
            f"{base_url}/api/orders/issues/{issue_id}/resolve?tenantId={tenant_a_id}", "PUT", None, owner_token
        )
        if success and code == 200:
            passed += 1
            results.append(("Owner A resolve issue - Positive", True, None))
        else:
            failed += 1
            results.append(("Owner A resolve issue - Positive", False, f"Expected 200, got {code} {body}"))
    else:
        failed += 1
        results.append(("Owner A resolve issue - Positive", False, "Skipped: issue_id not found"))

    # Clean up Tenant B
    request(f"{base_url}/api/tenants/{tenant_b_id}", "DELETE", None, admin_token)

    return passed, failed, results
