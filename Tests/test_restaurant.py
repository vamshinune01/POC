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
    new_restaurant_id = None

    # 1. Create Restaurant (POST)
    success, code, body = request(
        f"{base_url}/api/restaurants",
        "POST",
        {
            "name": unique_name,
            "description": "Integration testing restaurant",
            "phoneNumber": "555-111-2222",
            "email": "test@testkitchen.com",
            "city": "Atlanta",
            "state": "GA",
            "country": "USA",
            "taxPercentage": 8.5,
            "currency": "USD"
        },
        token
    )
    if success and code == 201:
        new_restaurant_id = body["data"]["id"]
        passed += 1
        results.append(("Create Restaurant", True, None))
    else:
        failed += 1
        results.append(("Create Restaurant", False, f"Expected 210, got {code} {body}"))

    # 2. Get All Restaurants (GET)
    if new_restaurant_id:
        success, code, body = request(f"{base_url}/api/restaurants", "GET", None, token)
        if success and code == 200 and any(r["id"] == new_restaurant_id for r in body["data"]):
            passed += 1
            results.append(("Get All Restaurants", True, None))
        else:
            failed += 1
            results.append(("Get All Restaurants", False, f"Expected 200 containing new ID, got {code}"))
    else:
        failed += 1
        results.append(("Get All Restaurants", False, "Skipped: creation failed"))

    # 3. Get Restaurant By ID (GET)
    if new_restaurant_id:
        success, code, body = request(f"{base_url}/api/restaurants/{new_restaurant_id}", "GET", None, token)
        if success and code == 200 and body["data"]["name"] == unique_name:
            passed += 1
            results.append(("Get Restaurant By ID", True, None))
        else:
            failed += 1
            results.append(("Get Restaurant By ID", False, f"Expected 200, got {code}"))
    else:
        failed += 1
        results.append(("Get Restaurant By ID", False, "Skipped: creation failed"))

    # 4. Update Restaurant (PUT)
    if new_restaurant_id:
        success, code, body = request(
            f"{base_url}/api/restaurants/{new_restaurant_id}",
            "PUT",
            {
                "id": new_restaurant_id,
                "name": f"{unique_name} (Updated)",
                "phoneNumber": "555-999-9999",
                "email": "test@testkitchen.com",
                "currency": "USD"
            },
            token
        )
        if success and code == 200 and body["data"]["name"] == f"{unique_name} (Updated)":
            passed += 1
            results.append(("Update Restaurant", True, None))
        else:
            failed += 1
            results.append(("Update Restaurant", False, f"Expected 200, got {code} {body}"))
    else:
        failed += 1
        results.append(("Update Restaurant", False, "Skipped: creation failed"))

    # 5. Delete Restaurant (DELETE)
    if new_restaurant_id:
        success, code, body = request(f"{base_url}/api/restaurants/{new_restaurant_id}", "DELETE", None, token)
        if success and code == 200 and body["data"] is True:
            passed += 1
            results.append(("Delete Restaurant", True, None))
        else:
            failed += 1
            results.append(("Delete Restaurant", False, f"Expected 200, got {code}"))
    else:
        failed += 1
        results.append(("Delete Restaurant", False, "Skipped: creation failed"))

    return passed, failed, results
