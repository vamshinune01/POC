import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, owner_token, admin_token, tenant_a_id):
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

    # 1. Admin creates Tenant B
    tenant_b_name = f"Isolated Tenant {int(time.time())}"
    success, code, body = request(
        f"{base_url}/api/tenants", "POST",
        {
            "name": tenant_b_name,
            "slug": tenant_b_name.lower().replace(' ', '-'),
            "description": "Tenant B for isolation test",
            "phoneNumber": "555-222-3333",
            "email": "tenantb@isolated.com",
            "city": "Dallas",
            "state": "TX",
            "country": "USA",
            "taxPercentage": 8.0,
            "currency": "USD"
        },
        admin_token
    )
    if not (success and code == 201):
        print(f"Failed to create Tenant B: {code} {body}")
        return 0, 1, [("Tenant B Setup", False, "Failed to create Tenant B")]

    tenant_b_id = body["data"]["id"]

    # Case 1: Owner A tries to access Tenant B dashboard summary - Negative (403)
    success, code, body = request(
        f"{base_url}/api/dashboard/{tenant_b_id}/summary", "GET", None, owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A access Tenant B dashboard - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A access Tenant B dashboard - Negative", False, f"Expected 403, got {code} {body}"))

    # Case 2: Owner A tries to retrieve Tenant B profile - Negative (403)
    success, code, body = request(
        f"{base_url}/api/tenants/{tenant_b_id}", "GET", None, owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A retrieve Tenant B profile - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A retrieve Tenant B profile - Negative", False, f"Expected 403, got {code} {body}"))

    # Case 3: Owner A tries to update Tenant B profile - Negative (403)
    success, code, body = request(
        f"{base_url}/api/tenants/{tenant_b_id}", "PUT",
        {
            "id": tenant_b_id,
            "name": "Hacked Tenant Name",
            "slug": "hacked-slug",
            "status": "Active",
            "phoneNumber": "555-666-7777",
            "email": "hacker@tenantb.com",
            "currency": "USD"
        },
        owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A update Tenant B profile - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A update Tenant B profile - Negative", False, f"Expected 403, got {code} {body}"))

    # Case 4: Owner A tries to delete Tenant B profile - Negative (403)
    success, code, body = request(
        f"{base_url}/api/tenants/{tenant_b_id}", "DELETE", None, owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A delete Tenant B profile - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A delete Tenant B profile - Negative", False, f"Expected 403, got {code} {body}"))

    # Case 5: Owner A tries to create a Menu Category for Tenant B - Negative (403)
    success, code, body = request(
        f"{base_url}/api/menucategories", "POST",
        {
            "tenantId": tenant_b_id,
            "name": "Hacked Category",
            "description": "Category created by Owner A in Tenant B",
            "displayOrder": 1
        },
        owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A create category in Tenant B - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A create category in Tenant B - Negative", False, f"Expected 403, got {code} {body}"))

    # Case 6: Owner A tries to fetch Menu Categories for Tenant B - Negative (403)
    success, code, body = request(
        f"{base_url}/api/menucategories?tenantId={tenant_b_id}", "GET", None, owner_token
    )
    if not success and code == 403:
        passed += 1
        results.append(("Owner A fetch categories for Tenant B - Negative", True, None))
    else:
        failed += 1
        results.append(("Owner A fetch categories for Tenant B - Negative", False, f"Expected 403, got {code} {body}"))

    # Clean up: Admin deletes Tenant B
    request(f"{base_url}/api/tenants/{tenant_b_id}", "DELETE", None, admin_token)

    return passed, failed, results
