import urllib.request
import urllib.error
import json
import sys

# Import test suites
import test_auth
import test_restaurant
import test_menu
import test_customer_cart
import test_orders
import test_dashboard
import test_bot_integration
import test_bot_multitenancy

base_url = "http://localhost:5041"
bot_api_key = "restaurantbot-demo-key"

# Seeded credentials
owner_email = "owner@restaurantbot.com"
owner_password = "OwnerP@ss123"

# Seeded IDs
restaurant_id = "c3333333-3333-3333-3333-333333333333"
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

def main():
    print("Initializing RestaurantBotPOC API Test Suite...")
    
    # 0. Health
    health_pass = verify_health()
    
    # Authenticate to get token for restricted endpoints
    token = get_owner_token()
    
    total_passed = 0
    total_failed = 0
    
    # 1. Auth Tests
    auth_p, auth_f, auth_res = test_auth.run_tests(base_url)
    total_passed += auth_p
    total_failed += auth_f
    
    # 2. Restaurant Tests
    rest_p, rest_f, rest_res = test_restaurant.run_tests(base_url, token)
    total_passed += rest_p
    total_failed += rest_f
    
    # 3. Menu Tests
    menu_p, menu_f, menu_res = test_menu.run_tests(base_url, token, restaurant_id)
    total_passed += menu_p
    total_failed += menu_f
    
    # 4. Customer Cart Tests
    cart_p, cart_f, cart_res = test_customer_cart.run_tests(base_url, restaurant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += cart_p
    total_failed += cart_f
    
    # 5. Orders Tests
    order_p, order_f, order_res = test_orders.run_tests(base_url, restaurant_id, menu_item_id, spice_level_id, addon_id)
    total_passed += order_p
    total_failed += order_f
    
    # 6. Dashboard Tests
    dash_p, dash_f, dash_res = test_dashboard.run_tests(base_url, token, restaurant_id, menu_item_id)
    total_passed += dash_p
    total_failed += dash_f
    
    # 7. Bot Integration Tests
    bot_p, bot_f, bot_res = test_bot_integration.run_tests(base_url, bot_api_key, restaurant_id, menu_item_id)
    total_passed += bot_p
    total_failed += bot_f

    # 8. Bot Multitenancy Tests
    multi_p, multi_f, multi_res = test_bot_multitenancy.run_tests(base_url, bot_api_key, restaurant_id, menu_item_id)
    total_passed += multi_p
    total_failed += multi_f
    
    print("\n=================================")
    print("RestaurantBotPOC API Test Suite")
    print("=================================\n")
    
    print(f"Health                  {'PASS' if health_pass else 'FAIL'}")
    print(f"Authentication          {'PASS' if auth_f == 0 else 'FAIL'} {auth_p}/{auth_p + auth_f}")
    print(f"Restaurant              {'PASS' if rest_f == 0 else 'FAIL'} {rest_p}/{rest_p + rest_f}")
    print(f"Menu                    {'PASS' if menu_f == 0 else 'FAIL'} {menu_p}/{menu_p + menu_f}")
    print(f"Customer Cart           {'PASS' if cart_f == 0 else 'FAIL'} {cart_p}/{cart_p + cart_f}")
    print(f"Orders                  {'PASS' if order_f == 0 else 'FAIL'} {order_p}/{order_p + order_f}")
    print(f"Dashboard               {'PASS' if dash_f == 0 else 'FAIL'} {dash_p}/{dash_p + dash_f}")
    print(f"Bot Integration         {'PASS' if bot_f == 0 else 'FAIL'} {bot_p}/{bot_p + bot_f}")
    print(f"Bot Multitenancy        {'PASS' if multi_f == 0 else 'FAIL'} {multi_p}/{multi_p + multi_f}")
    
    print("\n---------------------------------")
    print(f"TOTAL: {total_passed} TESTS PASSED")
    print(f"       {total_failed} FAILED")
    print("=================================")
    
    # Print details of any failures
    if total_failed > 0:
        print("\n!!! FAILURE DETAILS !!!")
        for suite, res in [("Auth", auth_res), ("Restaurant", rest_res), ("Menu", menu_res), ("Cart", cart_res), ("Orders", order_res), ("Dashboard", dash_res), ("Bot", bot_res), ("Multitenancy", multi_res)]:
            for name, success, err in res:
                if not success:
                    print(f"[{suite}] {name} failed: {err}")
        sys.exit(1)

if __name__ == "__main__":
    main()
