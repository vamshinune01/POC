import urllib.request
import urllib.error
import json
import time


def run_tests(base_url, admin_token, bot_api_key):
    """
    Adversarial test for Phase 1 tenant status enforcement: a tenant that has been suspended
    must not remain usable through any channel, even with an otherwise-valid credential.
    """
    passed = 0
    failed = 0
    results = []

    def request(url, method, payload=None, bearer_token=None, key=None):
        req_data = json.dumps(payload).encode('utf-8') if payload else None
        headers = {'Content-Type': 'application/json'}
        req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
        if bearer_token:
            req.add_header("Authorization", f"Bearer {bearer_token}")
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

    # 1. Admin creates a throwaway tenant
    tenant_name = f"Suspended Test Tenant {int(time.time())}"
    success, code, body = request(
        f"{base_url}/api/tenants", "POST",
        {
            "name": tenant_name,
            "slug": tenant_name.lower().replace(' ', '-'),
            "description": "Tenant for suspension enforcement test",
            "phoneNumber": "555-444-5555",
            "email": "suspend-test@example.com",
            "city": "Austin",
            "state": "TX",
            "country": "USA",
            "taxPercentage": 8.0,
            "currency": "USD"
        },
        admin_token
    )
    if not (success and code == 201):
        return 0, 1, [("Suspended Tenant Setup", False, f"Failed to create test tenant: {code} {body}")]

    tenant_id = body["data"]["id"]

    # 2. Confirm the tenant works normally while Active
    success, code, body = request(
        f"{base_url}/api/bot/session/start", "POST",
        {"tenantId": tenant_id, "phoneNumber": "5554445555", "channel": "Chat"},
        key=bot_api_key
    )
    if success and code == 200:
        passed += 1
        results.append(("Active tenant accepts bot session - Positive", True, None))
    else:
        failed += 1
        results.append(("Active tenant accepts bot session - Positive", False, f"Code: {code}, Body: {body}"))

    # 3. Admin suspends the tenant
    success, code, body = request(
        f"{base_url}/api/tenants/{tenant_id}", "PUT",
        {
            "id": tenant_id,
            "name": tenant_name,
            "slug": tenant_name.lower().replace(' ', '-'),
            "phoneNumber": "555-444-5555",
            "email": "suspend-test@example.com",
            "city": "Austin",
            "state": "TX",
            "country": "USA",
            "taxPercentage": 8.0,
            "currency": "USD",
            "pickupEnabled": False,
            "pickupPreparationTimeMinutes": 0,
            "status": "Suspended",
            "isActive": True
        },
        admin_token
    )
    if not success:
        return passed, failed + 1, results + [("Suspend Tenant", False, f"Failed to suspend: {code} {body}")]

    # 4. Suspended tenant must be rejected on the bot channel, even with a valid credential
    success, code, body = request(
        f"{base_url}/api/bot/session/start", "POST",
        {"tenantId": tenant_id, "phoneNumber": "5554445555", "channel": "Chat"},
        key=bot_api_key
    )
    if not success and code == 400:
        passed += 1
        results.append(("Suspended tenant rejects bot session - Negative", True, None))
    else:
        failed += 1
        results.append(("Suspended tenant rejects bot session - Negative", False, f"Expected 400, got {code}: {body}"))

    # 5. Suspended tenant's menu must also be unreachable via direct tenantId route
    success, code, body = request(f"{base_url}/api/bot/menu/{tenant_id}", "GET", key=bot_api_key)
    if not success and code in (400, 404):
        passed += 1
        results.append(("Suspended tenant rejects menu access - Negative", True, None))
    else:
        failed += 1
        results.append(("Suspended tenant rejects menu access - Negative", False, f"Expected 400/404, got {code}: {body}"))

    # 6. Suspended tenant's menu search must also be unreachable
    success, code, body = request(f"{base_url}/api/bot/menu/{tenant_id}/search?query=a", "GET", key=bot_api_key)
    if not success and code in (400, 404):
        passed += 1
        results.append(("Suspended tenant rejects menu search - Negative", True, None))
    else:
        failed += 1
        results.append(("Suspended tenant rejects menu search - Negative", False, f"Expected 400/404, got {code}: {body}"))

    return passed, failed, results
