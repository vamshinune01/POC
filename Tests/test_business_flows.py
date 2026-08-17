import urllib.request
import urllib.error
import json
import time
import uuid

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

    def log_result(name, is_success, expected, actual):
        nonlocal passed, failed
        if is_success:
            passed += 1
            results.append((name, True, None))
        else:
            failed += 1
            results.append((name, False, f"Expected {expected}, got {actual}"))

    print("\n--- Running Advanced Business Flow Boundary Tests ---")

    # Create Tenant B for isolation testing
    tenant_b_id = None
    tenant_b_name = f"Flow Tenant B {int(time.time())}"
    success, code, body = request(
        f"{base_url}/api/tenants", "POST",
        {
            "name": tenant_b_name,
            "slug": tenant_b_name.lower().replace(' ', '-'),
            "description": "Tenant B for Flow Tests",
            "phoneNumber": "555-888-0000",
            "email": "tenantb@flow.com",
            "city": "Seattle",
            "state": "WA",
            "country": "USA",
            "taxPercentage": 6.5,
            "currency": "USD"
        },
        admin_token
    )
    if success:
        tenant_b_id = body["data"]["id"]

    if not tenant_b_id:
        print("Failed to initialize Tenant B for Business Flow Testing.")
        return 0, 1, [("Flow Setup", False, "Failed to create Tenant B")]

    # Get a Category in Tenant B
    success, _, body = request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_b_id, "name": "Tenant B Category", "description": "Category for B", "displayOrder": 1},
        admin_token
    )
    tenant_b_cat_id = body["data"]["id"] if success else None

    # Get an Add-On in Tenant B
    success, _, body = request(
        f"{base_url}/api/addons", "POST",
        {"tenantId": tenant_b_id, "name": "Tenant B Addon", "description": "Addon in Tenant B", "price": 2.50, "isAvailable": True},
        admin_token
    )
    tenant_b_addon_id = body["data"]["id"] if success else None

    # ----------------------------------------------------
    # FLOW A: Cart Item Becomes Unavailable Before Checkout
    # ----------------------------------------------------
    # 1. Create a MenuItem in Tenant A
    menu_item_name = f"Temp Flow Item {int(time.time())}"
    success, _, body = request(
        f"{base_url}/api/menuitems", "POST",
        {
            "tenantId": tenant_a_id,
            "categoryId": "d1111111-1111-1111-1111-111111111111", # Seeded Category (Biryani)
            "name": menu_item_name,
            "price": 12.00,
            "preparationTimeMinutes": 10,
            "isAvailable": True,
            "spiceLevelIds": [spice_level_id]
        },
        owner_token
    )
    temp_item_id = body["data"]["id"]

    # 2. Create customer and add item to cart
    cust_phone = f"555{int(time.time()) % 10000000:07d}"
    success, _, body = request(
        f"{base_url}/api/customer", "POST",
        {"tenantId": tenant_a_id, "firstName": "Flow", "lastName": "User", "phoneNumber": cust_phone, "email": f"flow_{int(time.time())}@test.com"}
    )
    cust_id = body["data"]["id"]
    
    # Add to cart
    request(
        f"{base_url}/api/cart/items", "POST",
        {"restaurantCustomerId": cust_id, "menuItemId": temp_item_id, "quantity": 1, "spiceLevelId": spice_level_id}
    )

    # Verify Customer phone via OTP
    request(f"{base_url}/api/customer/otp/send", "POST", {"phoneNumber": cust_phone, "tenantId": tenant_a_id})
    request(f"{base_url}/api/customer/otp/verify", "POST", {"phoneNumber": cust_phone, "tenantId": tenant_a_id, "otpCode": "123456"})

    # 3. Disable item (Make Unavailable)
    request(
        f"{base_url}/api/menuitems/{temp_item_id}", "PUT",
        {
            "id": temp_item_id,
            "tenantId": tenant_a_id,
            "categoryId": "d1111111-1111-1111-1111-111111111111",
            "name": menu_item_name,
            "price": 12.00,
            "preparationTimeMinutes": 10,
            "isAvailable": False,
            "spiceLevelIds": [spice_level_id]
        },
        owner_token
    )

    # 4. Attempt Checkout
    success, code, body = request(
        f"{base_url}/api/orders/checkout", "POST",
        {
            "restaurantCustomerId": cust_id,
            "paymentMethod": "Card",
            "cardNumber": "1234123412341234",
            "expiryDate": "12/28",
            "cvv": "123"
        }
    )
    log_result("Flow A: Checkout Blocked for Unavailable Menu Item", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # Delete the temp item to clean up
    request(f"{base_url}/api/menuitems/{temp_item_id}", "DELETE", None, owner_token)


    # ----------------------------------------------------
    # FLOW B: Cart Add-on Cross-Tenant Hijacking Validation
    # ----------------------------------------------------
    # Try to add seeded MenuItem (Tenant A) with Tenant B's Addon ID to Tenant A customer's cart
    success, code, body = request(
        f"{base_url}/api/cart/items", "POST",
        {
            "restaurantCustomerId": cust_id,
            "menuItemId": menu_item_id, # Seeded menu item in Tenant A
            "quantity": 1,
            "addOnIds": [tenant_b_addon_id] # Addon in Tenant B
        }
    )
    log_result("Flow B: Block Cross-Tenant Add-on Association", not success and code == 400, "400 Bad Request", f"{code} {body}")


    # ----------------------------------------------------
    # FLOW C: OTP Verification Token Reuse / Consume Boundary
    # ----------------------------------------------------
    # 1. Clear cart & add valid item
    request(f"{base_url}/api/cart/{cust_id}", "DELETE")
    request(
        f"{base_url}/api/cart/items", "POST",
        {"restaurantCustomerId": cust_id, "menuItemId": menu_item_id, "quantity": 1}
    )

    # 2. Re-verify OTP to ensure clean verified token
    request(f"{base_url}/api/customer/otp/send", "POST", {"phoneNumber": cust_phone, "tenantId": tenant_a_id})
    request(f"{base_url}/api/customer/otp/verify", "POST", {"phoneNumber": cust_phone, "tenantId": tenant_a_id, "otpCode": "123456"})

    # 3. Checkout 1 (Positive)
    success, code, body = request(
        f"{base_url}/api/orders/checkout", "POST",
        {
            "restaurantCustomerId": cust_id,
            "paymentMethod": "Card",
            "cardNumber": "1234123412341234",
            "expiryDate": "12/28",
            "cvv": "123"
        }
    )
    log_result("Flow C.1: First Checkout Succeeds", success and code == 201, "201 Created", f"{code} {body}")
    order_id = body["data"]["orderId"] if success else None

    # 4. Add another item to cart
    request(
        f"{base_url}/api/cart/items", "POST",
        {"restaurantCustomerId": cust_id, "menuItemId": menu_item_id, "quantity": 1}
    )

    # 5. Checkout 2 (Double checkout without re-requesting OTP - now DELIBERATELY allowed).
    # Production hardening changed this: a verified OTP session is now valid for a 60-minute
    # window (OtpService.SessionValidityWindow) covering the whole guest visit, not consumed
    # after one checkout - consuming it would have broken post-checkout actions like viewing the
    # resulting order, which now also require the same verified-session check.
    success2, code2, body2 = request(
        f"{base_url}/api/orders/checkout", "POST",
        {
            "restaurantCustomerId": cust_id,
            "paymentMethod": "Card",
            "cardNumber": "1234123412341234",
            "expiryDate": "12/28",
            "cvv": "123"
        }
    )
    log_result("Flow C.2: OTP Session Reusable Within Window", success2 and code2 == 201, "201 Created", f"{code2} {body2}")


    # ----------------------------------------------------
    # FLOW D: Order Status Flow Tampering
    # ----------------------------------------------------
    # 1. Customer (unauthenticated/no-token) tries to update order status to preparing
    success, code, body = request(f"{base_url}/api/orders/{order_id}/status", "PUT", {"status": "Preparing"})
    log_result("Flow D.1: Reject Order Status Changes from Customer / No-Token", not success and code in [401, 403], "401/403 Reject", f"{code} {body}")

    # 2. Owner attempts an invalid transition: Accepted -> ReadyForPickup (skipping Preparing)
    # First: Owner accepts order (New -> Accepted)
    request(f"{base_url}/api/orders/{order_id}/status", "PUT", {"status": "Accepted"}, owner_token)
    
    # Try invalid transition: Accepted -> ReadyForPickup (Must go to Preparing first)
    success, code, body = request(
        f"{base_url}/api/orders/{order_id}/status", "PUT",
        {"status": "ReadyForPickup"},
        owner_token
    )
    log_result("Flow D.2: Enforce Sequential Status Transitions (Accepted to ReadyForPickup is Blocked)", not success and code == 400, "400 Bad Request", f"{code} {body}")


    # ----------------------------------------------------
    # FLOW E: Ticket Hijacking Protection
    # ----------------------------------------------------
    # Tenant B's owner tries to view Tenant A's issue queue or resolve an issue of Tenant A
    # Let's get Owner B credentials. Since we don't have separate owner credentials for Tenant B seeded,
    # we can test Owner A trying to fetch issues of Tenant B using the isolation route
    success, code, body = request(
        f"{base_url}/api/orders/issues?tenantId={tenant_b_id}", "GET", None, owner_token
    )
    log_result("Flow E.1: Prevent Merchant Owner from Querying Tenant B Tickets Queue", not success and code == 403, "403 Forbidden", f"{code} {body}")


    # Clean up: Admin deletes Tenant B
    request(f"{base_url}/api/tenants/{tenant_b_id}", "DELETE", None, admin_token)

    return passed, failed, results
