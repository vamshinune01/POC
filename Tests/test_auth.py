import urllib.request
import urllib.error
import json

def run_tests(base_url):
    passed = 0
    failed = 0
    results = []

    # Helper function to run request
    def test_case(name, url, method, payload=None):
        nonlocal passed, failed
        req_data = json.dumps(payload).encode('utf-8') if payload else None
        headers = {'Content-Type': 'application/json'} if req_data else {}
        req = urllib.request.Request(url, data=req_data, method=method, headers=headers)
        try:
            with urllib.request.urlopen(req) as r:
                body = json.loads(r.read().decode('utf-8'))
                return True, r.status, body
        except urllib.error.HTTPError as e:
            try:
                body = json.loads(e.read().decode('utf-8'))
            except Exception:
                body = {}
            return False, e.code, body
        except Exception as e:
            return False, 500, {"errors": [str(e)]}

    # Case 1: Positive Owner Login
    success, code, body = test_case(
        "Login Owner (Positive)",
        f"{base_url}/api/auth/login",
        "POST",
        {"email": "owner@restaurantbot.com", "password": "OwnerP@ss123"}
    )
    if success and code == 200 and "token" in body.get("data", {}):
        passed += 1
        results.append(("Login Owner", True, None))
    else:
        failed += 1
        results.append(("Login Owner", False, f"Expected 200 & token, got {code} {body}"))

    # Case 2: Negative Invalid Password
    success, code, body = test_case(
        "Login Invalid Password (Negative)",
        f"{base_url}/api/auth/login",
        "POST",
        {"email": "owner@restaurantbot.com", "password": "wrongpassword"}
    )
    if not success and code == 401:
        passed += 1
        results.append(("Invalid password rejected", True, None))
    else:
        failed += 1
        results.append(("Invalid password rejected", False, f"Expected 401, got {code} {body}"))

    # Case 3: Negative Empty Email
    success, code, body = test_case(
        "Login Empty Email (Negative)",
        f"{base_url}/api/auth/login",
        "POST",
        {"email": "", "password": "OwnerP@ss123"}
    )
    if not success and code == 400:
        passed += 1
        results.append(("Empty email rejected", True, None))
    else:
        failed += 1
        results.append(("Empty email rejected", False, f"Expected 400, got {code} {body}"))

    return passed, failed, results
