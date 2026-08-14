import urllib.request
import urllib.error
import json
import time
import uuid

def run_tests(base_url, owner_token, admin_token, tenant_a_id, menu_item_id, spice_level_id, addon_id):
    passed = 0
    failed = 0
    results = []

    # Helper function to execute requests
    def execute_request(url, method, payload=None, bearer_token=None, content_type="application/json", custom_headers=None):
        headers = {}
        if content_type:
            headers['Content-Type'] = content_type
        if bearer_token:
            headers['Authorization'] = f"Bearer {bearer_token}"
        if custom_headers:
            headers.update(custom_headers)
            
        req_data = None
        if payload is not None:
            if isinstance(payload, str):
                req_data = payload.encode('utf-8')
            else:
                req_data = json.dumps(payload).encode('utf-8')
                
        req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
        try:
            with urllib.request.urlopen(req) as r:
                body = r.read().decode('utf-8')
                try:
                    data = json.loads(body)
                except Exception:
                    data = body
                return True, r.status, data
        except urllib.error.HTTPError as e:
            body = e.read().decode('utf-8')
            try:
                data = json.loads(body)
            except Exception:
                data = body
            return False, e.code, data
        except Exception as e:
            return False, 500, {"errors": [str(e)]}

    # Setup Tenant B for testing cross-tenant isolation and role boundaries
    tenant_b_id = None
    tenant_b_name = f"Matrix Tenant B {int(time.time())}"
    success, code, body = execute_request(
        f"{base_url}/api/tenants", "POST",
        {
            "name": tenant_b_name,
            "slug": tenant_b_name.lower().replace(' ', '-'),
            "description": "Tenant B for Matrix Tests",
            "phoneNumber": "555-900-1111",
            "email": "tenantb@matrix.com",
            "city": "Boston",
            "state": "MA",
            "country": "USA",
            "taxPercentage": 5.0,
            "currency": "USD"
        },
        admin_token
    )
    if success and code == 201:
        tenant_b_id = body["data"]["id"]

    if not tenant_b_id:
        print("Failed to initialize Tenant B for Matrix Testing.")
        return 0, 1, [("Matrix Setup", False, "Failed to create Tenant B")]

    # Get a customer ID in Tenant A
    cust_email = f"matrix.cust.{int(time.time())}@example.com"
    success, _, body = execute_request(
        f"{base_url}/api/customer", "POST",
        {"tenantId": tenant_a_id, "firstName": "Matrix", "lastName": "User", "phoneNumber": "5551113333", "email": cust_email}
    )
    customer_id = body["data"]["id"] if success else None

    # Get a category ID in Tenant A
    success, _, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": f"Matrix Cat {int(time.time())}", "description": "Matrix Cat", "displayOrder": 1},
        owner_token
    )
    category_id = body["data"]["id"] if success else None

    # Get a menu item in Tenant A
    menu_item_name = f"Matrix Item {int(time.time())}"
    success, _, body = execute_request(
        f"{base_url}/api/menuitems", "POST",
        {
            "tenantId": tenant_a_id,
            "categoryId": category_id,
            "name": menu_item_name,
            "description": "Matrix Menu Item Description",
            "price": 10.99,
            "status": "Available",
            "preparationTimeMinutes": 15,
            "displayOrder": 1,
            "spiceLevelIds": [spice_level_id],
            "addOnIds": [addon_id]
        },
        owner_token
    )
    item_id = body["data"]["id"] if success else None

    # Report results helper
    def log_result(name, is_success, expected, actual):
        nonlocal passed, failed
        if is_success:
            passed += 1
            results.append((name, True, None))
        else:
            failed += 1
            results.append((name, False, f"Expected {expected}, got {actual}"))

    print("\n--- Running 20 Scenarios Matrix Tests ---")

    # ==========================================
    # SCENARIOS 1-20
    # ==========================================

    # 1. Happy Path: Get Menu Categories for Tenant A
    success, code, body = execute_request(f"{base_url}/api/menucategories?tenantId={tenant_a_id}", "GET", None, owner_token)
    log_result("1. Happy Path (Get Categories)", success and code == 200, "200 OK", f"{code} {body}")

    # 2. Missing Token: Attempt to create menu category without JWT
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": "No Token Cat", "displayOrder": 2}
    )
    log_result("2. Missing Token (Create Category)", not success and code == 401, "401 Unauthorized", f"{code} {body}")

    # 3. Malformed JWT: Attempt to create category with malformed Bearer
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": "Malformed Token Cat", "displayOrder": 2},
        bearer_token="badtoken123"
    )
    log_result("3. Malformed JWT (Create Category)", not success and code == 401, "401 Unauthorized", f"{code} {body}")

    # 4. Role Boundary Deficit: Accessing owner-only pending orders using no-role token
    success, code, body = execute_request(f"{base_url}/api/tenants", "GET", None, owner_token)
    log_result("4. Role Boundary Deficit (Owner accessing Admin-only GET tenants)", not success and code == 403, "403 Forbidden", f"{code} {body}")

    # 5. Cross-Tenant Data Breach: Owner A fetches Tenant B issues
    success, code, body = execute_request(f"{base_url}/api/orders/issues?tenantId={tenant_b_id}", "GET", None, owner_token)
    log_result("5. Cross-Tenant Breach (Owner A -> Tenant B Issues)", not success and code == 403, "403 Forbidden", f"{code} {body}")

    # 6. Missing Tenant Context: Create category omitting tenantId
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"name": "No Tenant Context Cat", "displayOrder": 2},
        owner_token
    )
    log_result("6. Missing Tenant Context (Omit tenantId)", not success and code in [400, 403], "400/403", f"{code} {body}")

    # 7. Invalid Tenant Identifier: Passing non-GUID tenantId
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": "invalid-guid", "name": "Bad Tenant Cat", "displayOrder": 2},
        owner_token
    )
    log_result("7. Invalid Tenant ID (Non-GUID)", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # 8. Non-Existent Tenant ID: Create category with a random UUID
    random_tenant_id = str(uuid.uuid4())
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": random_tenant_id, "name": "Random Tenant Cat", "displayOrder": 2},
        owner_token
    )
    log_result("8. Non-Existent Tenant ID (Random GUID)", not success and code in [400, 403, 404], "400/403/404", f"{code} {body}")

    # 9. Missing Required Fields: Create category with empty name
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": "", "displayOrder": 2},
        owner_token
    )
    log_result("9. Missing Required Field (Empty Name)", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # 10. Data Type Mismatch: Passing string instead of int for displayOrder
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": "Bad Type Cat", "displayOrder": "first"},
        owner_token
    )
    log_result("10. Data Type Mismatch (String for Int)", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # 11. Excessive String Length: Create category name exceeding limit
    long_name = "A" * 250
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": long_name, "displayOrder": 2},
        owner_token
    )
    log_result("11. Excessive String Length (250 chars)", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # 12. Negative/Zero Values: Create menu item with negative price
    success, code, body = execute_request(
        f"{base_url}/api/menuitems", "POST",
        {
            "tenantId": tenant_a_id,
            "categoryId": category_id,
            "name": "Negative Price Item",
            "price": -5.99,
            "status": "Available"
        },
        owner_token
    )
    log_result("12. Negative Values (Negative Price)", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # 13. Malformed JSON Structure: Send syntactically broken JSON
    broken_json = '{"tenantId": "' + tenant_a_id + '", "name": "Broken'
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        broken_json,
        owner_token
    )
    log_result("13. Malformed JSON Structure", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # 14. Invalid HTTP Method: Try to POST to GET-only health check
    success, code, body = execute_request(f"{base_url}/health", "POST", {"data": "test"})
    log_result("14. Invalid HTTP Method (POST /health)", not success and code in [405, 404], "405/404", f"{code} {body}")

    # 15. Missing Content-Type: Send write request without content-type header
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": "No Content Type", "displayOrder": 2},
        owner_token,
        content_type=""
    )
    log_result("15. Missing Content-Type Header", not success and code in [415, 400], "415/400", f"{code} {body}")

    # 16. Non-Existent Resource ID: Retrieve menu item by random GUID
    random_item_id = str(uuid.uuid4())
    success, code, body = execute_request(f"{base_url}/api/menuitems/{random_item_id}", "GET", None, owner_token, custom_headers={"X-Tenant-Id": tenant_a_id})
    log_result("16. Non-Existent Resource ID (GET menuitem/{guid})", not success and code == 404, "404 Not Found", f"{code} {body}")

    # 17. Duplicate Record Violations: Add duplicate Category Name validation
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": "Duplicate Cat", "displayOrder": 50},
        owner_token
    )
    success2, code2, body2 = execute_request(
        f"{base_url}/api/menucategories", "POST",
        {"tenantId": tenant_a_id, "name": "Duplicate Cat", "displayOrder": 50},
        owner_token
    )
    log_result("17. Duplicate Category Name Validation", not success2 and code2 == 400, "400 Bad Request", f"{code2} {body2}")

    # 18. Referential Integrity Failures: Try deleting category that has items
    success, code, body = execute_request(f"{base_url}/api/menucategories/{category_id}", "DELETE", None, owner_token)
    log_result("18. Referential Integrity Failure (Delete Category with Items)", not success and code == 400, "400 Bad Request", f"{code} {body}")

    # 19. SQL Injection Patterns: Verify string fields handle SQL characters safely
    sql_injection_payload = {
        "tenantId": tenant_a_id,
        "name": f"Cat' OR '1'='1 {int(time.time())}",
        "displayOrder": 20
    }
    success, code, body = execute_request(
        f"{base_url}/api/menucategories", "POST",
        sql_injection_payload,
        owner_token
    )
    log_result("19. SQL Injection Pattern Handled Safely", success and code in [200, 201], "200/201 (Safe Parameterized Query)", f"{code} {body}")

    # 20. Cross-Site Scripting (XSS): Send javascript tags in description
    xss_payload = {
        "tenantId": tenant_a_id,
        "categoryId": category_id,
        "name": "XSS Item",
        "description": "<script>alert('xss')</script>",
        "price": 5.00,
        "preparationTimeMinutes": 10,
        "status": "Available"
    }
    success, code, body = execute_request(
        f"{base_url}/api/menuitems", "POST",
        xss_payload,
        owner_token
    )
    log_result("20. XSS Scripts Handled Safely", success and code in [200, 201], "200/201 (Safe String storage)", f"{code} {body}")

    # Cleanup: Admin deletes Tenant B
    execute_request(f"{base_url}/api/tenants/{tenant_b_id}", "DELETE", None, admin_token)

    return passed, failed, results
