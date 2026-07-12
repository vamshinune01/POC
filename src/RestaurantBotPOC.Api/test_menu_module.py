import urllib.request
import urllib.error
import json
import time

base_url = "http://localhost:5041"
urls = {
    "login": f"{base_url}/api/auth/login",
    "categories": f"{base_url}/api/menucategories",
    "menuitems": f"{base_url}/api/menuitems",
    "addons": f"{base_url}/api/addons",
    "spicelevels": f"{base_url}/api/spicelevels"
}

print("Waiting 4 seconds for the server to start up and seed data...")
time.sleep(4)

# 1. Login as Owner
token = ""
restaurant_id = ""
try:
    print("\n--- 1. Logging in as Owner ---")
    login_data = {
        "email": "owner@restaurantbot.com",
        "password": "OwnerP@ss123"
    }
    req_data = json.dumps(login_data).encode('utf-8')
    req = urllib.request.Request(urls["login"], data=req_data, headers={'Content-Type': 'application/json'})
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        token = data["data"]["token"]
        restaurant_id = data["data"]["user"]["restaurantId"]
        print("Login Success!")
        print(f"Token: {token[:20]}...")
        print(f"Restaurant ID: {restaurant_id}")
except Exception as e:
    print(f"Login failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# Helper headers
headers = {
    "Content-Type": "application/json",
    "Authorization": f"Bearer {token}"
}

# 2. Get Seeded Spice Levels
print("\n--- 2. Fetching Seeded Spice Levels ---")
try:
    req = urllib.request.Request(urls["spicelevels"], headers=headers)
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        spice_levels = data["data"]
        print(f"Spice Levels Found: {len(spice_levels)}")
        for s in spice_levels:
            print(f" - {s['name']} (Order: {s['displayOrder']}, ID: {s['id']})")
        assert len(spice_levels) == 5, "Should have 5 spice levels seeded"
except Exception as e:
    print(f"Spice level fetch failed: {e}")

# 3. Get Seeded Menu Categories
print("\n--- 3. Fetching Seeded Menu Categories ---")
biryani_category_id = ""
try:
    req = urllib.request.Request(f"{urls['categories']}?restaurantId={restaurant_id}", headers=headers)
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        categories = data["data"]
        print(f"Categories Found: {len(categories)}")
        for c in categories:
            print(f" - {c['name']} (ID: {c['id']})")
            if c['name'] == "Biryani":
                biryani_category_id = c['id']
        assert biryani_category_id != "", "Should find seeded 'Biryani' category"
except Exception as e:
    print(f"Category fetch failed: {e}")

# 4. Get Seeded Add-ons
print("\n--- 4. Fetching Seeded Add-ons ---")
addon_ids = {}
try:
    req = urllib.request.Request(f"{urls['addons']}?restaurantId={restaurant_id}", headers=headers)
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        addons = data["data"]
        print(f"Add-ons Found: {len(addons)}")
        for a in addons:
            print(f" - {a['name']} (Price: ${a['price']}, ID: {a['id']})")
            addon_ids[a['name']] = a['id']
        assert len(addons) == 3, "Should have 3 add-ons seeded"
except Exception as e:
    print(f"Add-on fetch failed: {e}")

# 5. Get Seeded Menu Item (Chicken Dum Biryani)
print("\n--- 5. Fetching Seeded Menu Item & Relationships ---")
try:
    req = urllib.request.Request(f"{urls['menuitems']}?restaurantId={restaurant_id}", headers=headers)
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        items = data["data"]
        print(f"Menu Items Found: {len(items)}")
        for item in items:
            print(f" - Item: {item['name']}")
            print(f"   Category ID: {item['categoryId']}")
            print(f"   Price: ${item['price']}")
            print(f"   Preparation Time: {item['preparationTimeMinutes']} min")
            print(f"   Spice Levels Configured: {[s['name'] for s in item['spiceLevels']]}")
            print(f"   Add-ons Configured: {[a['name'] for a in item['addOns']]}")
            
            assert item['name'] == "Chicken Dum Biryani"
            assert len(item['spiceLevels']) == 3, "Dum Biryani should have 3 spice levels"
            assert len(item['addOns']) == 3, "Dum Biryani should have 3 add-ons"
except Exception as e:
    print(f"Menu item fetch failed: {e}")

# 6. Verify duplicate category name constraint
print("\n--- 6. Creating duplicate Category (Should Fail) ---")
try:
    payload = {
        "restaurantId": restaurant_id,
        "name": "Biryani",
        "description": "Duplicate category attempt."
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(urls["categories"], data=req_data, headers=headers)
    with urllib.request.urlopen(req) as response:
        print("FAILED: Allowed duplicate category name creation!")
except urllib.error.HTTPError as e:
    print(f"Success: Duplicate category blocked. Status: {e.code}")
    data = json.loads(e.read().decode('utf-8'))
    print(f"Errors: {data.get('errors')}")

# 7. Verify duplicate menu item name constraint inside category
print("\n--- 7. Creating duplicate Menu Item in category (Should Fail) ---")
try:
    payload = {
        "restaurantId": restaurant_id,
        "categoryId": biryani_category_id,
        "name": "Chicken Dum Biryani",
        "price": 12.99,
        "preparationTimeMinutes": 15
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(urls["menuitems"], data=req_data, headers=headers)
    with urllib.request.urlopen(req) as response:
        print("FAILED: Allowed duplicate menu item name creation!")
except urllib.error.HTTPError as e:
    print(f"Success: Duplicate menu item blocked. Status: {e.code}")
    data = json.loads(e.read().decode('utf-8'))
    print(f"Errors: {data.get('errors')}")

# 8. Verify Price and Prep Time rules
print("\n--- 8. Creating Menu Item with Invalid Price & Prep Time (Should Fail validation) ---")
try:
    payload = {
        "restaurantId": restaurant_id,
        "categoryId": biryani_category_id,
        "name": "Validation Test Item",
        "price": -5.0,
        "preparationTimeMinutes": 0
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(urls["menuitems"], data=req_data, headers=headers)
    with urllib.request.urlopen(req) as response:
        print("FAILED: Allowed invalid price/prep time!")
except urllib.error.HTTPError as e:
    print(f"Success: Validation rules caught invalid values. Status: {e.code}")
    data = json.loads(e.read().decode('utf-8'))
    print(f"Validation errors returned: {data.get('errors')}")

# 9. Verify Category delete constraint (active items exist)
print("\n--- 9. Deleting Category with Active Items (Should Fail) ---")
try:
    req = urllib.request.Request(f"{urls['categories']}/{biryani_category_id}", headers=headers, method='DELETE')
    with urllib.request.urlopen(req) as response:
        print("FAILED: Deleted category containing active menu items!")
except urllib.error.HTTPError as e:
    print(f"Success: Category deletion blocked. Status: {e.code}")
    data = json.loads(e.read().decode('utf-8'))
    print(f"Error returned: {data.get('errors')}")

# 10. Verify Add-on delete constraint (referenced by items)
print("\n--- 10. Deleting Referenced Add-on (Should Fail) ---")
egg_addon_id = addon_ids.get("Extra Egg")
try:
    req = urllib.request.Request(f"{urls['addons']}/{egg_addon_id}", headers=headers, method='DELETE')
    with urllib.request.urlopen(req) as response:
        print("FAILED: Deleted referenced add-on!")
except urllib.error.HTTPError as e:
    print(f"Success: Add-on deletion blocked. Status: {e.code}")
    data = json.loads(e.read().decode('utf-8'))
    print(f"Error returned: {data.get('errors')}")

# 11. Create a new Category & Menu Item, Soft Delete, and verify lifecycle
print("\n--- 11. Testing Category & Menu Item lifecycle (Create, Update, Delete) ---")
try:
    # A. Create Category
    import uuid
    unique_suffix = uuid.uuid4().hex[:6]
    lifecycle_cat_name = f"Desserts_{unique_suffix}"
    lifecycle_item_name = f"Rasmalai_{unique_suffix}"

    payload = {
        "restaurantId": restaurant_id,
        "name": lifecycle_cat_name,
        "description": "Sweet treats and pastries."
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(urls["categories"], data=req_data, headers=headers)
    with urllib.request.urlopen(req) as response:
        cat_data = json.loads(response.read().decode('utf-8'))
        dessert_cat_id = cat_data["data"]["id"]
        print(f"Desserts Category Created. ID: {dessert_cat_id}")

    # B. Create Menu Item under Desserts
    payload = {
        "restaurantId": restaurant_id,
        "categoryId": dessert_cat_id,
        "name": lifecycle_item_name,
        "description": "Soft cottage cheese patties in sweetened milk.",
        "price": 5.99,
        "preparationTimeMinutes": 10,
        "spiceLevelIds": [],
        "addOnIds": []
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(urls["menuitems"], data=req_data, headers=headers)
    with urllib.request.urlopen(req) as response:
        item_data = json.loads(response.read().decode('utf-8'))
        rasmalai_id = item_data["data"]["id"]
        print(f"Menu Item '{lifecycle_item_name}' Created. ID: {rasmalai_id}")

    # C. Update Menu Item (add Raita as add-on just to test update connection)
    raita_addon_id = addon_ids.get("Raita")
    payload = {
        "id": rasmalai_id,
        "restaurantId": restaurant_id,
        "categoryId": dessert_cat_id,
        "name": f"{lifecycle_item_name} Premium",
        "price": 6.99,
        "preparationTimeMinutes": 8,
        "spiceLevelIds": [],
        "addOnIds": [raita_addon_id]
    }
    req_data = json.dumps(payload).encode('utf-8')
    req = urllib.request.Request(f"{urls['menuitems']}/{rasmalai_id}", data=req_data, headers=headers, method='PUT')
    with urllib.request.urlopen(req) as response:
        update_data = json.loads(response.read().decode('utf-8'))
        print(f"Menu Item updated successfully. New Name: {update_data['data']['name']}, Price: ${update_data['data']['price']}, Add-ons: {[a['name'] for a in update_data['data']['addOns']]}")

    # D. Soft Delete Menu Item
    req = urllib.request.Request(f"{urls['menuitems']}/{rasmalai_id}", headers=headers, method='DELETE')
    with urllib.request.urlopen(req) as response:
        print("Menu item deleted successfully.")

    # E. Verify Menu Item is Soft Deleted (not retrievable)
    try:
        req = urllib.request.Request(f"{urls['menuitems']}/{rasmalai_id}", headers=headers)
        with urllib.request.urlopen(req) as response:
            print("FAILED: Soft-deleted menu item is still retrievable!")
    except urllib.error.HTTPError as e:
        print(f"Success: Soft-deleted menu item returned {e.code} (Not Found)")

    # F. Delete Dessert Category (should succeed now that item is soft-deleted)
    req = urllib.request.Request(f"{urls['categories']}/{dessert_cat_id}", headers=headers, method='DELETE')
    with urllib.request.urlopen(req) as response:
        print("Dessert category deleted successfully.")
        
except Exception as e:
    print(f"Lifecycle test failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")
