import urllib.request
import urllib.error
import json
import time

def run_tests(base_url, token):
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

    unique_name = f"Test Kitchen {int(time.time())}"
    new_tenant_id = None

    # 1. Create Tenant (POST)
    success, code, body = request(
        f"{base_url}/api/tenants",
        "POST",
        {
            "name": unique_name,
            "slug": unique_name.lower().replace(' ', '-'),
            "description": "Integration testing tenant",
            "phoneNumber": "555-111-2222",
            "email": f"test_{int(time.time())}@testkitchen.com",
            "city": "Atlanta",
            "state": "GA",
            "country": "USA",
            "taxPercentage": 8.5,
            "currency": "USD"
        },
        token
    )
    if success and code == 201:
        new_tenant_id = body["data"]["id"]
        passed += 1
        results.append(("Create Tenant", True, None))
    else:
        failed += 1
        results.append(("Create Tenant", False, f"Expected 210, got {code} {body}"))

    # 2. Get All Tenants (GET)
    if new_tenant_id:
        success, code, body = request(f"{base_url}/api/tenants", "GET", None, token)
        if success and code == 200 and any(r["id"] == new_tenant_id for r in body["data"]):
            passed += 1
            results.append(("Get All Tenants", True, None))
        else:
            failed += 1
            results.append(("Get All Tenants", False, f"Expected 200 containing new ID, got {code}"))
    else:
        failed += 1
        results.append(("Get All Tenants", False, "Skipped: creation failed"))

    # 3. Get Tenant By ID (GET)
    if new_tenant_id:
        success, code, body = request(f"{base_url}/api/tenants/{new_tenant_id}", "GET", None, token)
        if success and code == 200 and body["data"]["name"] == unique_name:
            passed += 1
            results.append(("Get Tenant By ID", True, None))
        else:
            failed += 1
            results.append(("Get Tenant By ID", False, f"Expected 200, got {code}"))
    else:
        failed += 1
        results.append(("Get Tenant By ID", False, "Skipped: creation failed"))

    # 4. Update Tenant (PUT)
    if new_tenant_id:
        success, code, body = request(
            f"{base_url}/api/tenants/{new_tenant_id}",
            "PUT",
            {
                "id": new_tenant_id,
                "name": f"{unique_name} (Updated)",
                "slug": unique_name.lower().replace(' ', '-') + "-updated",
                "status": "Active",
                "phoneNumber": "555-999-9999",
                "email": "test@testkitchen.com",
                "currency": "USD"
            },
            token
        )
        if success and code == 200 and body["data"]["name"] == f"{unique_name} (Updated)":
            passed += 1
            results.append(("Update Tenant", True, None))
        else:
            failed += 1
            results.append(("Update Tenant", False, f"Expected 200, got {code} {body}"))
    else:
        failed += 1
        results.append(("Update Tenant", False, "Skipped: creation failed"))

    # 5. Delete Tenant (DELETE)
    if new_tenant_id:
        success, code, body = request(f"{base_url}/api/tenants/{new_tenant_id}", "DELETE", None, token)
        if success and code == 200 and body["data"] is True:
            passed += 1
            results.append(("Delete Tenant", True, None))
        else:
            failed += 1
            results.append(("Delete Tenant", False, f"Expected 200, got {code}"))
    else:
        failed += 1
        results.append(("Delete Tenant", False, "Skipped: creation failed"))

    return passed, failed, results
