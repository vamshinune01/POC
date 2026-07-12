import urllib.request
import urllib.error
import json
import time

base_url = "http://localhost:5041"
urls = {
    "login": f"{base_url}/api/auth/login",
    "restaurants": f"{base_url}/api/restaurants"
}

print("Waiting 4 seconds for the server to start up and seed data...")
time.sleep(4)

# 1. Login as Owner
token = ""
owner_restaurant_id = ""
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
        owner_restaurant_id = data["data"]["user"]["restaurantId"]
        print("Login Success!")
        print(f"Token: {token[:20]}...")
        print(f"Owner's Associated Restaurant ID: {owner_restaurant_id}")
        assert owner_restaurant_id == "c3333333-3333-3333-3333-333333333333", "Seeded owner should be linked to restaurant C3333333-3333-3333-3333-333333333333"
except Exception as e:
    print(f"Login failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 2. Get Seeded Restaurant (Authenticated)
try:
    print("\n--- 2. Fetching Seeded Restaurant details ---")
    req = urllib.request.Request(f"{urls['restaurants']}/{owner_restaurant_id}")
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print("Retrieve Seeded Restaurant Success!")
        print(f"Name: {data['data']['name']}")
        print(f"Phone: {data['data']['phoneNumber']}")
        print(f"City: {data['data']['city']}")
        assert data["data"]["name"] == "Demo Indian Kitchen", "Name should be Demo Indian Kitchen"
except Exception as e:
    print(f"Fetch failed: {e}")

# 3. Get All Restaurants (Authenticated)
try:
    print("\n--- 3. Fetching all active restaurants ---")
    req = urllib.request.Request(urls["restaurants"])
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print("Fetch all Success!")
        print(f"Active count: {len(data['data'])}")
        for r in data['data']:
            print(f" - {r['name']} ({r['id']})")
except Exception as e:
    print(f"Fetch all failed: {e}")

# 4. Anonymous Access Check
try:
    print("\n--- 4. Checking Anonymous Access protection ---")
    req = urllib.request.Request(urls["restaurants"])
    with urllib.request.urlopen(req) as response:
        print("FAILED: Anonymous access was allowed!")
except urllib.error.HTTPError as e:
    print(f"Success: Anonymous access denied as expected. Status: {e.code}")
except Exception as e:
    print(f"Access check error: {e}")

# 5. Create a new Restaurant
new_id = ""
import time
unique_suffix = str(int(time.time()))
restaurant_name = f"Spicy Indian Bistro {unique_suffix}"

try:
    print("\n--- 5. Creating a new restaurant profile ---")
    restaurant_data = {
        "name": restaurant_name,
        "description": "Authentic North & South Indian cuisine.",
        "phoneNumber": "555-019-2834",
        "email": "bistro@spicyindian.com",
        "website": "https://spicyindianbistro.com",
        "addressLine1": "123 Curry Ave",
        "city": "Austin",
        "state": "Texas",
        "postalCode": "78701",
        "country": "USA",
        "pickupEnabled": True,
        "pickupPreparationTimeMinutes": 25,
        "taxPercentage": 8.25,
        "currency": "USD",
        "timeZone": "Central Standard Time"
    }
    req_data = json.dumps(restaurant_data).encode('utf-8')
    req = urllib.request.Request(urls["restaurants"], data=req_data, headers={'Content-Type': 'application/json'})
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        new_id = data["data"]["id"]
        print(f"Success: Created new restaurant. ID: {new_id}, Name: {data['data']['name']}")
except Exception as e:
    print(f"Creation failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 6. Verify duplicate name check rule
try:
    print("\n--- 6. Verifying duplicate name check constraint ---")
    restaurant_data = {
        "name": restaurant_name,
        "phoneNumber": "555-999-9999",
        "email": "another@spicyindian.com",
        "pickupPreparationTimeMinutes": 10,
        "taxPercentage": 5.0,
        "currency": "USD"
    }
    req_data = json.dumps(restaurant_data).encode('utf-8')
    req = urllib.request.Request(urls["restaurants"], data=req_data, headers={'Content-Type': 'application/json'})
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        print("FAILED: Duplicate name creation was allowed!")
except urllib.error.HTTPError as e:
    print(f"Success: Duplicate name rejected. Status: {e.code}")
    data = json.loads(e.read().decode('utf-8'))
    print(f"Errors returned: {data.get('errors')}")

# 7. Update Restaurant
try:
    print("\n--- 7. Updating restaurant details ---")
    update_data = {
        "id": new_id,
        "name": f"{restaurant_name} (Updated)",
        "description": "Premium Indian Fusion Cuisine",
        "phoneNumber": "555-019-2834",
        "email": "bistro@spicyindian.com",
        "website": "https://spicyindianbistro.com",
        "addressLine1": "456 Spice Lane",
        "city": "Austin",
        "state": "Texas",
        "postalCode": "78701",
        "country": "USA",
        "pickupEnabled": True,
        "pickupPreparationTimeMinutes": 20,
        "taxPercentage": 8.5,
        "currency": "USD",
        "timeZone": "Central Standard Time",
        "isActive": True
    }
    req_data = json.dumps(update_data).encode('utf-8')
    req = urllib.request.Request(f"{urls['restaurants']}/{new_id}", data=req_data, headers={'Content-Type': 'application/json'}, method='PUT')
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print("Update Success!")
        print(f"Updated Name: {data['data']['name']}")
        print(f"Updated Description: {data['data']['description']}")
        print(f"Updated Address: {data['data']['addressLine1']}")
        assert data["data"]["name"] == f"{restaurant_name} (Updated)", "Name update should be saved"
except Exception as e:
    print(f"Update failed: {e}")
    if isinstance(e, urllib.error.HTTPError):
        print(f"Error detail: {e.read().decode('utf-8')}")

# 8. Soft Delete Restaurant
try:
    print("\n--- 8. Performing Soft Delete on restaurant ---")
    req = urllib.request.Request(f"{urls['restaurants']}/{new_id}", method='DELETE')
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        data = json.loads(response.read().decode('utf-8'))
        print(f"Delete Success! Response: {data['data']}")
        assert data["data"] is True
except Exception as e:
    print(f"Delete failed: {e}")

# 9. Verify Soft Deleted entity cannot be retrieved
try:
    print("\n--- 9. Verifying retrieval of soft-deleted entity ---")
    req = urllib.request.Request(f"{urls['restaurants']}/{new_id}")
    req.add_header("Authorization", f"Bearer {token}")
    with urllib.request.urlopen(req) as response:
        print("FAILED: Soft deleted restaurant was retrieved!")
except urllib.error.HTTPError as e:
    print(f"Success: Soft-deleted restaurant correctly not found. Status: {e.code}")
except Exception as e:
    print(f"Retrieval error: {e}")
