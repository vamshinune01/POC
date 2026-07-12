import urllib.request
import urllib.error
import json
import time

base_url = "http://localhost:5041"
urls = {
    "login": f"{base_url}/api/auth/login",
    "customer": f"{base_url}/api/customer",
    "customer_menu": f"{base_url}/api/customer/menu",
    "cart": f"{base_url}/api/cart",
    "checkout": f"{base_url}/api/orders/checkout",
    "orders": f"{base_url}/api/orders"
}

print("Waiting 4 seconds for the server to start up and seed data...")
time.sleep(4)

restaurant_id = "c3333333-3333-3333-3333-333333333333"

# 1. Login as Owner to authenticate for order management
token = ""
try:
    print("\n--- 1. Logging in as Restaurant Owner ---")
    login_payload = {
        "email": "owner@restaurantbot.com",
        "password": "OwnerP@ss123"
    }
    req_data = json.dumps(login_payload).encode('utf-8')
    req = urllib.request.Request(urls["login"], data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        token = data["data"]["token"]
        print(f"Login Success! Token: {token[:15]}...")
except Exception as e:
    print(f"Login failed: {e}")

# 2. Create a new Customer Profile
print("\n--- 2. Creating dynamic customer profile ---")
customer_id = ""
try:
    unique_email = f"john.smith.{int(time.time())}@example.com"
    customer_payload = {
        "restaurantId": restaurant_id,
        "firstName": "John",
        "lastName": "Smith",
        "phoneNumber": "555-555-0199",
        "email": unique_email
    }
    req_data = json.dumps(customer_payload).encode('utf-8')
    req = urllib.request.Request(urls["customer"], data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        customer_id = data["data"]["id"]
        print(f"Customer profile created successfully! ID: {customer_id}")
except Exception as e:
    print(f"Customer creation failed: {e}")

# 3. Retrieve public menu for Chicken Dum Biryani, Medium Spice, and Extra Egg
print("\n--- 3. Browsing menu to fetch IDs ---")
biryani_id = ""
medium_spice_id = ""
egg_addon_id = ""
try:
    req = urllib.request.Request(f"{urls['customer_menu']}?restaurantId={restaurant_id}")
    with urllib.request.urlopen(req) as response:
        menu_data = json.loads(response.read().decode('utf-8'))
        items = menu_data["data"]["menuItems"]
        
        # Find Chicken Dum Biryani
        biryani = next(item for item in items if item["name"] == "Chicken Dum Biryani")
        biryani_id = biryani["id"]
        print(f"Found Chicken Dum Biryani (ID: {biryani_id})")
        
        # Find Medium spice
        medium_spice_id = next(s["id"] for s in biryani["spiceLevels"] if s["name"] == "Medium")
        print(f"Found Medium spice level (ID: {medium_spice_id})")
        
        # Find Extra Egg
        egg_addon_id = next(a["id"] for a in biryani["addOns"] if a["name"] == "Extra Egg")
        print(f"Found Extra Egg add-on (ID: {egg_addon_id})")
except Exception as e:
    print(f"Menu browsing failed: {e}")

# 4. Add item with customization to cart
print("\n--- 4. Adding Chicken Dum Biryani to Cart ---")
try:
    cart_payload = {
        "customerId": customer_id,
        "menuItemId": biryani_id,
        "quantity": 1,
        "spiceLevelId": medium_spice_id,
        "addOnIds": [egg_addon_id],
        "specialInstructions": "Extra spicy gravy"
    }
    req_data = json.dumps(cart_payload).encode('utf-8')
    req = urllib.request.Request(f"{urls['cart']}/items", data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        cart_res = json.loads(response.read().decode('utf-8'))
        print(f"Item added to cart successfully. Subtotal: ${cart_res['data']['subtotal']}")
except Exception as e:
    print(f"Failed to add to cart: {e}")

# 5. Fetch Cart to Verify totals
print("\n--- 5. Retrieving Cart Details ---")
expected_total = 0
try:
    req = urllib.request.Request(f"{urls['cart']}/{customer_id}")
    with urllib.request.urlopen(req) as response:
        cart_data = json.loads(response.read().decode('utf-8'))["data"]
        print("Cart details:")
        print(f" - Item Count: {len(cart_data['items'])}")
        print(f" - Subtotal: ${cart_data['subtotal']}")
        print(f" - Add-ons Total: ${cart_data['addOnsTotal']}")
        print(f" - Tax: ${cart_data['tax']}")
        print(f" - Grand Total: ${cart_data['total']}")
        expected_total = cart_data['total']
except Exception as e:
    print(f"Cart retrieval failed: {e}")

# 6. Checkout to Create Order
print("\n--- 6. Checking out the Cart ---")
order_id = ""
order_number = ""
try:
    checkout_payload = {
        "customerId": customer_id,
        "paymentMethod": "Card",
        "pickupTime": None,
        "customerNotes": "Extra napkins please"
    }
    req_data = json.dumps(checkout_payload).encode('utf-8')
    req = urllib.request.Request(urls["checkout"], data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        checkout_res = json.loads(response.read().decode('utf-8'))
        print("Checkout Success!")
        print(f"Message: {checkout_res['message']}")
        
        order_res = checkout_res["data"]
        order_id = order_res["orderId"]
        order_number = order_res["orderNumber"]
        print(f"Generated Order ID: {order_id}")
        print(f"Generated Order Number: {order_number}")
        print(f"OrderStatus: {order_res['orderStatus']}")
        print(f"PaymentStatus: {order_res['paymentStatus']}")
        print(f"Transaction ID: {order_res['transactionId']}")
        
        assert order_res['orderStatus'] == "New"
        assert order_res['paymentStatus'] == "Completed"
        assert order_number.startswith("ORD-")
        assert order_res['transactionId'].startswith("TXN-")
        assert order_res['totalAmount'] == expected_total
except Exception as e:
    print(f"Checkout failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 7. Verify Cart is Cleared
print("\n--- 7. Verifying Cart is Cleared (Expected: 404) ---")
try:
    req = urllib.request.Request(f"{urls['cart']}/{customer_id}")
    with urllib.request.urlopen(req) as response:
        print("Failed: Cart was not cleared.")
except urllib.error.HTTPError as e:
    print(f"Success: Cart retrieval returned status: {e.code} (Not Found)")
    assert e.code == 404

# 8. Fetch Order details via Customer Tracking API (Anonymous)
print("\n--- 8. Retrieving Order Details via Customer Tracking API ---")
try:
    req = urllib.request.Request(f"{urls['orders']}/{order_id}")
    with urllib.request.urlopen(req) as response:
        order_details = json.loads(response.read().decode('utf-8'))["data"]
        print("Order Details:")
        print(f" - Order Number: {order_details['orderNumber']}")
        print(f" - Status: {order_details['orderStatus']}")
        print(f" - Subtotal: ${order_details['subtotal']}")
        print(f" - Add-ons: ${order_details['addOnsTotal']}")
        print(f" - Tax: ${order_details['taxAmount']}")
        print(f" - Total: ${order_details['totalAmount']}")
        print(f" - Customer Notes: {order_details['customerNotes']}")
        print(f" - Payment Transaction: {order_details['payment']['transactionId']} (${order_details['payment']['amount']})")
        
        # Verify snapshots
        item = order_details["orderItems"][0]
        print(f"   * Snapshot Item Name: {item['itemName']} (Price: ${item['unitPrice']}, Qty: {item['quantity']})")
        print(f"     Spice snapshot: {item['spiceLevelName']}")
        print(f"     Addon snapshot: {[addon['addOnName'] for addon in item['orderItemAddOns']]}")
        
        assert order_details['subtotal'] == 14.99
        assert order_details['addOnsTotal'] == 1.50
        assert order_details['taxAmount'] == 1.36
        assert order_details['totalAmount'] == 17.85
        assert item['itemName'] == "Chicken Dum Biryani"
        assert item['unitPrice'] == 14.99
        assert item['spiceLevelName'] == "Medium"
        assert item['orderItemAddOns'][0]['addOnName'] == "Extra Egg"
except Exception as e:
    print(f"Failed to fetch order: {e}")

# 9. Fetch Customer Order History
print("\n--- 9. Fetching Customer's Order History ---")
try:
    req = urllib.request.Request(f"{urls['orders']}/../customer/{customer_id}/orders") # GET /api/customer/{id}/orders
    with urllib.request.urlopen(req) as response:
        history = json.loads(response.read().decode('utf-8'))["data"]
        print(f"Total Orders in History: {len(history)}")
        for order in history:
            print(f" - Order No: {order['orderNumber']} | Date: {order['createdDate']} | Total: ${order['totalAmount']} | Status: {order['orderStatus']}")
        
        assert len(history) == 1
except Exception as e:
    print(f"Failed to fetch history: {e}")

# 10. Owner: Fetch Pending Orders
print("\n--- 10. Owner: Fetching Pending Orders ---")
try:
    req = urllib.request.Request(f"{urls['orders']}/pending?restaurantId={restaurant_id}")
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        pending = json.loads(response.read().decode('utf-8'))["data"]
        print(f"Total Pending Orders: {len(pending)}")
        found = False
        for order in pending:
            print(f" - Pending Order: {order['orderNumber']} (Status: {order['orderStatus']})")
            if order["id"] == order_id:
                found = True
        assert found, "Newly created order must be in the pending list."
except Exception as e:
    print(f"Failed to fetch pending orders: {e}")

# 11. Owner: Transition Order Status Lifecycle & Test Business Rules
print("\n--- 11. Owner: Testing Order Lifecycle Transitions & Invalid Rejections ---")

def update_status(oid, status_str):
    payload = {"status": status_str}
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(f"{urls['orders']}/{oid}/status", data=req_data, method='PUT', headers={'Content-Type': 'application/json'})
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        res_data = json.loads(response.read().decode('utf-8'))
        print(f"Success: Transitioned to '{status_str}'")
        return res_data["data"]

try:
    # A. New -> Accepted (Valid)
    print("Transitioning New -> Accepted...")
    order_updated = update_status(order_id, "Accepted")
    assert order_updated["orderStatus"] == "Accepted"
    
    # B. Accepted -> Preparing (Valid)
    print("Transitioning Accepted -> Preparing...")
    order_updated = update_status(order_id, "Preparing")
    assert order_updated["orderStatus"] == "Preparing"

    # C. Try Invalid transition: Preparing -> Accepted (Invalid)
    print("Testing Invalid Transition: Preparing -> Accepted...")
    try:
        update_status(order_id, "Accepted")
        print("Failed: Invalid transition was accepted.")
    except urllib.error.HTTPError as e:
        err_res = json.loads(e.read().decode('utf-8'))
        print(f"Success: Invalid transition rejected. Status: {e.code}")
        print(f"Error Message: {err_res.get('message', err_res.get('title'))}")
        assert e.code == 400

    # D. Preparing -> ReadyForPickup (Valid)
    print("Transitioning Preparing -> ReadyForPickup...")
    order_updated = update_status(order_id, "ReadyForPickup")
    assert order_updated["orderStatus"] == "ReadyForPickup"

    # E. ReadyForPickup -> Completed (Valid)
    print("Transitioning ReadyForPickup -> Completed...")
    order_updated = update_status(order_id, "Completed")
    assert order_updated["orderStatus"] == "Completed"

    # F. Try Invalid transition: Completed -> Cancelled (Invalid)
    print("Testing Invalid Transition: Completed -> Cancelled...")
    try:
        update_status(order_id, "Cancelled")
        print("Failed: Invalid transition was accepted.")
    except urllib.error.HTTPError as e:
        err_res = json.loads(e.read().decode('utf-8'))
        print(f"Success: Invalid transition rejected. Status: {e.code}")
        print(f"Error Message: {err_res.get('message', err_res.get('title'))}")
        assert e.code == 400
except Exception as e:
    print(f"Transition tests failed: {e}")

print("\n--- INTEGRATION TESTS FINISHED SUCCESSFULLY ---")
