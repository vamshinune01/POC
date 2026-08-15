import urllib.request
import urllib.error
import json
import sys

# Import test suites
import test_auth
import test_tenant
import test_menu
import test_customer_cart
import test_orders
import test_dashboard
import test_bot_integration
import test_bot_multitenancy
import test_otp_flow
import test_tenant_isolation
import test_customer_issues
import test_matrix
import test_business_flows
import test_suspended_tenant

base_url = "http://localhost:5041"
bot_api_key = "9b29cd72a8294f18f1fce462ff1c9bd9da693b494ebaf13051041f0b3a8533ec"  # demo shared-gateway TenantBotCredential

# Seeded credentials
owner_email = "owner@tenantbot.com"
owner_password = "OwnerP@ss123"

# Seeded IDs
tenant_id = "c3333333-3333-3333-3333-333333333333"
menu_item_id = "f1111111-1111-1111-1111-111111111111"
spice_level_id = "11111111-2222-2222-2222-222222222222" # Medium
addon_id = "e1111111-1111-1111-1111-111111111111" # Extra Egg

def verify_health():
    url = f"{base_url}/health"
    try:
        with urllib.request.urlopen(url) as r:
            body = json.loads(r.read().decode('utf-8'))
            if r.status == 200 and body.get("status") == "Healthy":
                return True
    except Exception:
        pass
    return False

def get_owner_token():
    url = f"{base_url}/api/auth/login"
    payload = {"email": owner_email, "password": owner_password}
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(url, data=req_data, headers={'Content-Type': 'application/json'}, method='POST')
    try:
        with urllib.request.urlopen(req) as r:
            body = json.loads(r.read().decode('utf-8'))
            return body["data"]["token"]
    except Exception as e:
        print(f"Failed to authenticate owner: {e}")
        sys.exit(1)

def get_admin_token():
    url = f"{base_url}/api/auth/login"
    payload = {"email": "admin@tenantbot.com", "password": "AdminP@ss123"}
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(url, data=req_data, headers={'Content-Type': 'application/json'}, method='POST')
    try:
        with urllib.request.urlopen(req) as r:
            body = json.loads(r.read().decode('utf-8'))
            return body["data"]["token"]
    except Exception as e:
        print(f"Failed to authenticate admin: {e}")
        sys.exit(1)

def main():
    print("Initializing RestaurantBotPOC API Test Suite...")
    
    # 0. Health
    health_pass = verify_health()
    
    # Authenticate to get token for restricted endpoints
    token = get_owner_token()
    admin_token = get_admin_token()
    
    total_passed = 0
    total_failed = 0
    
    # 1. Auth Tests
    auth_p, auth_f, auth_res = test_auth.run_tests(base_url)
    total_passed += auth_p
    total_failed += auth_f
    
    # 2. Tenant Tests
    rest_p, rest_f, rest_res = test_tenant.run_tests(base_url, admin_token)
    total_passed += rest_p
    total_failed += rest_f
    
    # 3. Menu Tests
    menu_p, menu_f, menu_res = test_menu.run_tests(base_url, token, tenant_id)
    total_passed += menu_p
    total_failed += menu_f
    
    # 4. Customer Cart Tests
    cart_p, cart_f, cart_res = test_customer_cart.run_tests(base_url, tenant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += cart_p
    total_failed += cart_f
    
    # 5. Orders Tests
    order_p, order_f, order_res = test_orders.run_tests(base_url, tenant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += order_p
    total_failed += order_f
    
    # 6. Dashboard Tests
    dash_p, dash_f, dash_res = test_dashboard.run_tests(base_url, token, tenant_id, menu_item_id)
    total_passed += dash_p
    total_failed += dash_f
    
    # 7. Bot Integration Tests
    bot_p, bot_f, bot_res = test_bot_integration.run_tests(base_url, bot_api_key, tenant_id, menu_item_id)
    total_passed += bot_p
    total_failed += bot_f
 
    # 8. Bot Multitenancy Tests
    multi_p, multi_f, multi_res = test_bot_multitenancy.run_tests(base_url, bot_api_key, tenant_id, menu_item_id)
    total_passed += multi_p
    total_failed += multi_f
 
    # 9. OTP Flow Tests
    otp_p, otp_f, otp_res = test_otp_flow.run_tests(base_url, tenant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += otp_p
    total_failed += otp_f
 
    # 10. Tenant Isolation Tests
    iso_p, iso_f, iso_res = test_tenant_isolation.run_tests(base_url, token, admin_token, tenant_id)
    total_passed += iso_p
    total_failed += iso_f
 
    # 11. Customer Issues Tests
    issue_p, issue_f, issue_res = test_customer_issues.run_tests(base_url, token, admin_token, tenant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += issue_p
    total_failed += issue_f
 
    # 12. Matrix 20 Scenario Tests
    matrix_p, matrix_f, matrix_res = test_matrix.run_tests(base_url, token, admin_token, tenant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += matrix_p
    total_failed += matrix_f

    # 13. Advanced Business Flow Tests
    flow_p, flow_f, flow_res = test_business_flows.run_tests(base_url, token, admin_token, tenant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += flow_p
    total_failed += flow_f

    # 14. Suspended Tenant Enforcement Tests
    susp_p, susp_f, susp_res = test_suspended_tenant.run_tests(base_url, admin_token, bot_api_key)
    total_passed += susp_p
    total_failed += susp_f

    print("\n=================================")
    print("RestaurantBotPOC API Test Suite")
    print("=================================\n")
    
    print(f"Health                  {'PASS' if health_pass else 'FAIL'}")
    print(f"Authentication          {'PASS' if auth_f == 0 else 'FAIL'} {auth_p}/{auth_p + auth_f}")
    print(f"Tenant                  {'PASS' if rest_f == 0 else 'FAIL'} {rest_p}/{rest_p + rest_f}")
    print(f"Menu                    {'PASS' if menu_f == 0 else 'FAIL'} {menu_p}/{menu_p + menu_f}")
    print(f"Customer Cart           {'PASS' if cart_f == 0 else 'FAIL'} {cart_p}/{cart_p + cart_f}")
    print(f"Orders                  {'PASS' if order_f == 0 else 'FAIL'} {order_p}/{order_p + order_f}")
    print(f"Dashboard               {'PASS' if dash_f == 0 else 'FAIL'} {dash_p}/{dash_p + dash_f}")
    print(f"Bot Integration         {'PASS' if bot_f == 0 else 'FAIL'} {bot_p}/{bot_p + bot_f}")
    print(f"Bot Multitenancy        {'PASS' if multi_f == 0 else 'FAIL'} {multi_p}/{multi_p + multi_f}")
    print(f"OTP Flow                {'PASS' if otp_f == 0 else 'FAIL'} {otp_p}/{otp_p + otp_f}")
    print(f"Tenant Isolation        {'PASS' if iso_f == 0 else 'FAIL'} {iso_p}/{iso_p + iso_f}")
    print(f"Customer Issues         {'PASS' if issue_f == 0 else 'FAIL'} {issue_p}/{issue_p + issue_f}")
    print(f"Matrix Scenarios        {'PASS' if matrix_f == 0 else 'FAIL'} {matrix_p}/{matrix_p + matrix_f}")
    print(f"Business Flows          {'PASS' if flow_f == 0 else 'FAIL'} {flow_p}/{flow_p + flow_f}")
    print(f"Suspended Tenant        {'PASS' if susp_f == 0 else 'FAIL'} {susp_p}/{susp_p + susp_f}")

    print("\n---------------------------------")
    print(f"TOTAL: {total_passed} TESTS PASSED")
    print(f"       {total_failed} FAILED")
    print("=================================")
    
    # Print details of any failures
    if total_failed > 0:
        print("\n!!! FAILURE DETAILS !!!")
        for suite, res in [("Auth", auth_res), ("Tenant", rest_res), ("Menu", menu_res), ("Cart", cart_res), ("Orders", order_res), ("Dashboard", dash_res), ("Bot", bot_res), ("Multitenancy", multi_res), ("OTP Flow", otp_res), ("Isolation", iso_res), ("Issues", issue_res), ("Matrix Scenarios", matrix_res), ("Business Flows", flow_res), ("Suspended Tenant", susp_res)]:
            for name, success, err in res:
                if not success:
                    print(f"[{suite}] {name} failed: {err}")
        sys.exit(1)

if __name__ == "__main__":
    main()
