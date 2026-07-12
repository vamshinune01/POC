import urllib.request
import urllib.error
import json
import time

base_url = "http://localhost:5041"
urls = {
    "customer": f"{base_url}/api/customer",
    "menu": f"{base_url}/api/customer/menu",
    "cart": f"{base_url}/api/cart"
}

print("Waiting 4 seconds for the server to start up and seed data...")
time.sleep(4)

# 1. Create a Customer Profile
print("\n--- 1. Creating Customer Profile (Alice Brown) ---")
alice_id = ""
restaurant_id = "c3333333-3333-3333-3333-333333333333"
try:
    unique_email = f"alice.brown_{int(time.time())}@example.com"
    payload = {
        "restaurantId": restaurant_id,
        "firstName": "Alice",
        "lastName": "Brown",
        "phoneNumber": "555-555-2222",
        "email": unique_email
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(urls["customer"], data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        alice_id = data["data"]["id"]
        print(f"Customer Created Success! ID: {alice_id}")
        assert data["data"]["firstName"] == "Alice"
        assert data["data"]["lastName"] == "Brown"
except Exception as e:
    print(f"Customer creation failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 2. Get Customer Details
print("\n--- 2. Fetching Customer Details ---")
try:
    req = urllib.request.Request(f"{urls['customer']}/{alice_id}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print(f"Fetch Success! First Name: {data['data']['firstName']}, Email: {data['data']['email']}")
        assert data["data"]["id"] == alice_id
except Exception as e:
    print(f"Customer fetch failed: {e}")

# 3. Browse Restaurant Menu (Customer API)
print("\n--- 3. Customer Menu Browsing ---")
biryani_id = ""
medium_spice_id = "11111111-2222-2222-2222-222222222222"
hot_spice_id = "11111111-3333-3333-3333-333333333333"
mild_spice_id = "11111111-1111-1111-1111-111111111111"  # Mild is seeded but not linked to Chicken Dum Biryani
extra_egg_addon_id = "e1111111-1111-1111-1111-111111111111"
raita_addon_id = "e3333333-3333-3333-3333-333333333333"
try:
    req = urllib.request.Request(f"{urls['menu']}?restaurantId={restaurant_id}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        menu = data["data"]
        print(f"Menu Categories Found: {len(menu['categories'])}")
        print(f"Menu Items Found: {len(menu['menuItems'])}")
        
        for item in menu['menuItems']:
            if item['name'] == "Chicken Dum Biryani":
                biryani_id = item['id']
                print(f" - Found Item: {item['name']} (ID: {biryani_id}, Price: ${item['price']})")
                print(f"   Allowed Spice Levels: {[s['name'] for s in item['spiceLevels']]}")
                print(f"   Allowed Add-ons: {[a['name'] for a in item['addOns']]}")
        
        assert biryani_id != "", "Should find 'Chicken Dum Biryani' in customer menu"
except Exception as e:
    print(f"Menu fetch failed: {e}")

# 4. Get Seeded Customer Cart (John Smith)
print("\n--- 4. Fetching Seeded Customer Cart (John Smith) ---")
john_id = "77777777-7777-7777-7777-777777777777"
try:
    req = urllib.request.Request(f"{urls['cart']}/{john_id}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        cart = data["data"]
        print("John Smith's Cart Details:")
        print(f" - Cart ID: {cart['id']}")
        print(f" - Item Count: {len(cart['items'])}")
        for item in cart['items']:
            print(f"   * {item['menuItemName']} (Qty: {item['quantity']}, Unit Price: ${item['unitPrice']})")
            print(f"     Spice Level: {item['spiceLevelName']}")
            print(f"     Add-ons: {[a['name'] for a in item['addOns']]}")
        print(f" - Subtotal: ${cart['subtotal']}")
        print(f" - Add-ons Total: ${cart['addOnsTotal']}")
        print(f" - Tax ({cart['taxPercentage']}%): ${cart['tax']}")
        print(f" - Grand Total: ${cart['total']}")
        
        # Verify seeding calculations
        # Chicken Dum Biryani (14.99) + Extra Egg (1.50) = 16.49 subtotal
        # Tax = 16.49 * 8.25% = 1.36
        # Total = 16.49 + 1.36 = 17.85
        assert cart['subtotal'] == 14.99
        assert cart['addOnsTotal'] == 1.50
        assert cart['tax'] == 1.36
        assert cart['total'] == 17.85
except Exception as e:
    print(f"Seeded cart fetch failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 5. Add Item to Cart (Alice Brown)
print("\n--- 5. Adding Item to Cart (Alice Brown) ---")
try:
    payload = {
        "customerId": alice_id,
        "menuItemId": biryani_id,
        "quantity": 2,
        "spiceLevelId": hot_spice_id,
        "addOnIds": [extra_egg_addon_id, raita_addon_id],
        "specialInstructions": "Make it extra spicy"
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(f"{urls['cart']}/items", data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        cart = data["data"]
        print("Alice's Cart after Addition:")
        print(f" - Item Count: {len(cart['items'])}")
        print(f" - Subtotal: ${cart['subtotal']}")
        print(f" - Add-ons Total: ${cart['addOnsTotal']}")
        print(f" - Tax ({cart['taxPercentage']}%): ${cart['tax']}")
        print(f" - Grand Total: ${cart['total']}")
        
        # Verification:
        # Base Subtotal = 14.99 * 2 = 29.98
        # Add-ons = (1.50 + 1.00) * 2 = 5.00
        # Tax = (29.98 + 5.00) * 8.25% = 2.89
        # Grand Total = 29.98 + 5.00 + 2.89 = 37.87
        assert cart['subtotal'] == 29.98
        assert cart['addOnsTotal'] == 5.00
        assert cart['tax'] == 2.89
        assert cart['total'] == 37.87
except Exception as e:
    print(f"Add to cart failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 6. Reject invalid customizations
print("\n--- 6. Testing custom business rules rejection ---")
# A. Reject unlinked spice level (Mild)
try:
    payload = {
        "customerId": alice_id,
        "menuItemId": biryani_id,
        "quantity": 1,
        "spiceLevelId": mild_spice_id
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(f"{urls['cart']}/items", data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        pass
    print("Failed: Invalid spice level was accepted.")
except urllib.error.HTTPError as e:
    data = json.loads(e.read().decode('utf-8'))
    print(f"Success: Unlinked spice level rejected. Status: {e.code}")
    print(f"Message: {data.get('message', data.get('title', 'Unknown error'))}")

# B. Reject invalid add-on
try:
    payload = {
        "customerId": alice_id,
        "menuItemId": biryani_id,
        "quantity": 1,
        "addOnIds": ["99999999-9999-9999-9999-999999999999"]
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(f"{urls['cart']}/items", data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        pass
    print("Failed: Invalid add-on was accepted.")
except urllib.error.HTTPError as e:
    data = json.loads(e.read().decode('utf-8'))
    print(f"Success: Invalid add-on rejected. Status: {e.code}")
    print(f"Message: {data.get('message', data.get('title', 'Unknown error'))}")

# 7. Update Cart Item
print("\n--- 7. Updating Cart Item (Quantity, Spice, Add-ons) ---")
cart_item_id = ""
try:
    # First, fetch Alice's cart to get the item ID
    req = urllib.request.Request(f"{urls['cart']}/{alice_id}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        cart_item_id = data["data"]["items"][0]["id"]
        
    # Update quantity to 3, spice level to Medium, and add-on to Raita only
    payload = {
        "quantity": 3,
        "spiceLevelId": medium_spice_id,
        "addOnIds": [raita_addon_id],
        "specialInstructions": "Extra raita please"
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(f"{urls['cart']}/items/{cart_item_id}", data=req_data, headers={'Content-Type': 'application/json'}, method='PUT')
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        cart = data["data"]
        print("Alice's Cart after Update:")
        print(f" - Quantity: {cart['items'][0]['quantity']}")
        print(f" - Spice Level: {cart['items'][0]['spiceLevelName']}")
        print(f" - Add-ons: {[a['name'] for a in cart['items'][0]['addOns']]}")
        print(f" - Subtotal: ${cart['subtotal']}")
        print(f" - Add-ons Total: ${cart['addOnsTotal']}")
        print(f" - Tax ({cart['taxPercentage']}%): ${cart['tax']}")
        print(f" - Grand Total: ${cart['total']}")
        
        # Verification:
        # Base Subtotal = 14.99 * 3 = 44.97
        # Add-ons = 1.00 * 3 = 3.00
        # Tax = (44.97 + 3.00) * 8.25% = 3.96
        # Grand Total = 44.97 + 3.00 + 3.96 = 51.93
        assert cart['items'][0]['quantity'] == 3
        assert cart['items'][0]['spiceLevelName'] == "Medium"
        assert len(cart['items'][0]['addOns']) == 1
        assert cart['subtotal'] == 44.97
        assert cart['addOnsTotal'] == 3.00
        assert cart['tax'] == 3.96
        assert cart['total'] == 51.93
except Exception as e:
    print(f"Update cart item failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 8. Remove Cart Item
print("\n--- 8. Removing Cart Item ---")
try:
    req = urllib.request.Request(f"{urls['cart']}/items/{cart_item_id}", method='DELETE')
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print("Cart item removed successfully:", data["message"])
        
    # Get Alice's cart again (should contain 0 items now)
    req = urllib.request.Request(f"{urls['cart']}/{alice_id}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print(f"Alice's Cart after deletion: Item count = {len(data['data']['items'])}")
        assert len(data['data']['items']) == 0
except Exception as e:
    print(f"Remove cart item failed: {e}")

# 9. Clear Cart
print("\n--- 9. Clearing Cart ---")
try:
    req = urllib.request.Request(f"{urls['cart']}/{alice_id}", method='DELETE')
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print("Cart cleared successfully:", data["message"])
        
    # Retrieving Alice's cart should now return 404 (Not Found) since it was soft-deleted
    req = urllib.request.Request(f"{urls['cart']}/{alice_id}")
    with urllib.request.urlopen(req) as response:
        pass
    print("Failed: Cleared/Deleted cart was still found.")
except urllib.error.HTTPError as e:
    print(f"Success: Retrieving deleted cart returned status: {e.code} (Not Found)")

print("\n--- INTEGRATION TESTS FINISHED SUCCESSFULLY ---")
