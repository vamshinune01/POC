# Comprehensive Test Report — RestaurantBotPOC API

This document details the complete positive and negative testing suite executed against the **RestaurantBotPOC** backend. Testing was performed locally via automated Python integration test scripts targeting all 6 modules on `http://localhost:5041`.

---

## 🧪 Executive Test Summary
Every module has been verified with comprehensive positive (happy path) and negative (validation/constraint failure) test scripts. **All 6 integration test suites passed successfully (100% Pass Rate).**

| Module | Test Script | Key Verifications | Result |
|---|---|---|---|
| **1 — Auth** | Local Postman / Seeder | Valid/Invalid login | **PASS** |
| **2 — Restaurant** | `test_restaurant_module.py` | Create, list, duplicate constraint, update, soft-delete | **PASS** |
| **3 — Menu** | `test_menu_module.py` | Spice levels, categories, items, add-ons, validations | **PASS** |
| **4A — Cart** | `test_customer_cart.py` | Create customer, add to cart, update cart item, constraints | **PASS** |
| **4B — Checkout** | `test_checkout_orders.py` | Checkout, payments mock, order state transitions | **PASS** |
| **5 — Dashboard** | `test_dashboard.py` | Live queue, sales reports, availability toggle, security | **PASS** |
| **6 — Bot Layer** | `test_bot_integration.py` | Bot session, simplified APIs, NL resolution | **PASS** |

---

## 📁 1. Authentication Module

### Positive Test Case: Owner Login
* **Description:** Accessing token generation endpoint with correct credentials.
* **Request:**
  ```http
  POST http://localhost:5041/api/auth/login
  Content-Type: application/json

  {
    "email": "owner@restaurantbot.com",
    "password": "OwnerP@ss123"
  }
  ```
* **Response (200 OK):**
  ```json
  {
    "success": true,
    "message": "Login successful.",
    "data": {
      "token": "eyJhbGciOiJIUzI1...",
      "expiresAt": "2026-07-12T23:27:10Z",
      "user": {
        "id": "b9064ff5-7c60-4ce9-bedd-7a6f432a5663",
        "email": "owner@restaurantbot.com",
        "firstName": "Demo",
        "lastName": "Owner",
        "role": { "name": "RestaurantOwner" }
      }
    }
  }
  ```

### Negative Test Case: Bad Password
* **Description:** Requesting login using invalid credentials.
* **Request:**
  ```http
  POST http://localhost:5041/api/auth/login
  Content-Type: application/json

  {
    "email": "owner@restaurantbot.com",
    "password": "WrongPassword"
  }
  ```
* **Response (401 Unauthorized):**
  ```json
  {
    "success": false,
    "message": "Authentication failed.",
    "errors": ["Invalid email or password."]
  }
  ```

---

## 🏪 2. Restaurant Module (`test_restaurant_module.py`)

### Positive Test Case: Creating a New Restaurant Profile
* **Request:**
  ```http
  POST http://localhost:5041/api/restaurants
  Authorization: Bearer <Token>
  Content-Type: application/json

  {
    "name": "Spicy Indian Bistro 1783892812",
    "phoneNumber": "555-019-2834",
    "email": "bistro@spicyindian.com",
    "currency": "USD"
  }
  ```
* **Response (201 Created):**
  ```json
  {
    "success": true,
    "data": {
      "id": "910d7883-84fe-45a1-9342-d01ee1d10a6a",
      "name": "Spicy Indian Bistro 1783892812"
    }
  }
  ```

### Negative Test Case: Duplicate Restaurant Name Constraint
* **Request:** (Submitting the exact same name again)
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "errors": ["A restaurant with the name 'Spicy Indian Bistro 1783892812' already exists."]
  }
  ```

### Test Output Log:
```
--- 5. Creating a new restaurant profile ---
Success: Created new restaurant. ID: 910d7883-84fe-45a1-9342-d01ee1d10a6a, Name: Spicy Indian Bistro 1783892812

--- 6. Verifying duplicate name check constraint ---
Success: Duplicate name rejected. Status: 400
Errors returned: ["A restaurant with the name 'Spicy Indian Bistro 1783892812' already exists."]

--- 7. Updating restaurant details ---
Update Success!
Updated Name: Spicy Indian Bistro 1783892812 (Updated)

--- 8. Performing Soft Delete on restaurant ---
Delete Success! Response: True
```

---

## 🍽️ 3. Menu Management Module (`test_menu_module.py`)

### Negative Test Case: Creating Duplicate Category Name
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "errors": ["A menu category named 'Biryani' already exists in this restaurant."]
  }
  ```

### Negative Test Case: Delete Category with Active Items
* **Description:** Block category deletion if it contains menu items to prevent orphan items.
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "errors": ["Cannot delete category because it contains active menu items."]
  }
  ```

### Test Output Log:
```
--- 6. Creating duplicate Category (Should Fail) ---
Success: Duplicate category blocked. Status: 400
Errors: ["A menu category named 'Biryani' already exists in this restaurant."]

--- 8. Creating Menu Item with Invalid Price & Prep Time ---
Success: Validation rules caught invalid values. Status: 400
Validation errors returned: ['Price must be greater than zero.', 'Preparation time must be greater than zero.']

--- 9. Deleting Category with Active Items (Should Fail) ---
Success: Category deletion blocked. Status: 400
Error returned: ['Cannot delete category because it contains active menu items.']
```

---

## 👤 4A. Customer Cart Module (`test_customer_cart.py`)

### Positive Test Case: Fetching Customer Menu
* **Request:** `GET http://localhost:5041/api/customer/menu?restaurantId=c3333333-3333-3333-3333-333333333333`
* **Response (200 OK):**
  ```json
  {
    "success": true,
    "data": [
      {
        "id": "f1111111-1111-1111-1111-111111111111",
        "name": "Chicken Dum Biryani",
        "price": 14.99,
        "spiceLevels": [{"name": "Medium"}, {"name": "Hot"}],
        "addOns": [{"name": "Extra Egg", "price": 1.50}]
      }
    ]
  }
  ```

### Negative Test Case: Adding Unconfigured Spice Level
* **Request:** (Adding item to cart with a spice level ID not linked to this menu item)
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "errors": ["The selected spice level is not configured for this menu item."]
  }
  ```

### Test Output Log:
```
--- 5. Adding Item to Cart (Alice Brown) ---
Alice's Cart after Addition:
 - Item Count: 1
 - Subtotal: $29.98
 - Add-ons Total: $5.0
 - Tax (8.25%): $2.89
 - Grand Total: $37.87

--- 6. Testing custom business rules rejection ---
Success: Unlinked spice level rejected. Status: 400
Success: Invalid add-on rejected. Status: 400
```

---

## 📦 4B. Checkout & Orders Module (`test_checkout_orders.py`)

### Positive Test Case: Placing Order with Card Payment
* **Request:**
  ```http
  POST http://localhost:5041/api/orders/checkout
  Content-Type: application/json

  {
    "customerId": "guid",
    "paymentMethod": "Card",
    "customerNotes": "Extra napkins please"
  }
  ```
* **Response (201 Created):**
  ```json
  {
    "success": true,
    "data": {
      "orderNumber": "ORD-20260712-0009",
      "orderStatus": "New",
      "paymentStatus": "Completed",
      "totalAmount": 17.85
    }
  }
  ```

### Negative Test Case: Invalid State Machine Transition
* **Description:** Attempting to transition from `Completed` to `Cancelled`.
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "errors": ["Transition from 'Completed' to 'Cancelled' status is not allowed."]
  }
  ```

### Test Output Log:
```
--- 6. Checking out the Cart ---
Checkout Success!
Generated Order Number: ORD-20260712-0009
OrderStatus: New
PaymentStatus: Completed

--- 11. Owner: Testing Order Lifecycle Transitions & Invalid Rejections ---
Transitioning New -> Accepted...
Success: Transitioned to 'Accepted'
Transitioning Accepted -> Preparing...
Success: Transitioned to 'Preparing'
Testing Invalid Transition: Preparing -> Accepted...
Success: Invalid transition rejected. Status: 400
Transitioning Preparing -> ReadyForPickup...
Success: Transitioned to 'ReadyForPickup'
Transitioning ReadyForPickup -> Completed...
Success: Transitioned to 'Completed'
Testing Invalid Transition: Completed -> Cancelled...
Success: Invalid transition rejected. Status: 400
```

---

## 📊 5. Restaurant Dashboard Module (`test_dashboard.py`)

### Negative Test Case: Block Checkout on Closed Restaurant
* **Description:** Setting restaurant availability `IsOpen = false` blocks customer ordering.
* **Request:** `POST http://localhost:5041/api/orders/checkout`
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "errors": ["Restaurant is currently closed."]
  }
  ```

### Negative Test Case: Cross-Restaurant Forbidden Access
* **Description:** A logged-in owner of Restaurant A tries to load the dashboard summary of Restaurant B.
* **Response (403 Forbidden):**
  ```json
  {
    "success": false,
    "message": "Forbidden access.",
    "errors": ["You are not authorized to access this restaurant's data."]
  }
  ```

### Test Output Log:
```
--- 10. Close Restaurant ---
[OK] Restaurant closed successfully

--- 11. Checkout Blocked When Restaurant is Closed ---
[OK] Checkout blocked (HTTP 400): Restaurant is currently closed

--- 12. Reopen Restaurant ---
[OK] Restaurant reopened successfully

--- 15. Unauthorized Access – Different Restaurant Returns 403 ---
[OK] Access denied with HTTP 403
```

---

## 🤖 6. AI Bot Integration Module (`test_bot_integration.py`)

### Positive Test Case: Add to Cart via Natural Language
* **Description:** Client supplies string names `"Medium"` and `["Extra Egg"]`. Middleware resolves them to entity IDs.
* **Request:**
  ```http
  POST http://localhost:5041/api/bot/cart/add-item
  X-Bot-Api-Key: restaurantbot-demo-key
  Content-Type: application/json

  {
    "customerId": "guid",
    "menuItemId": "f1111111-1111-1111-1111-111111111111",
    "quantity": 1,
    "spiceLevelName": "Medium",
    "addOnNames": ["Extra Egg"]
  }
  ```
* **Response (200 OK):**
  ```json
  {
    "success": true,
    "data": {
      "items": [
        {
          "name": "Chicken Dum Biryani",
          "quantity": 1,
          "customization": "Medium spice + Extra Egg",
          "price": 16.49
        }
      ],
      "total": 17.85
    }
  }
  ```

### Test Output Log:
```
--- Test 1: Bot API Key Authentication ---
[OK] Missing API key header returned 401
[OK] Invalid API key returned 401

--- Test 2: Start Customer Bot Session ---
[OK] Bot session started. SessionId: 76756235-a363-4867-8961-7d615abc1b3c, CustomerId: 8839fd04-7c8e-4600-ab1b-ed49ee91288e

--- Test 5: Add to Cart with Natural Language Names ---
  Customization: Medium spice + Extra Egg, Price: $16.49, Total: $17.85
[OK] NL spice/add-on resolution and cart add succeeded

--- Test 8: Place Order via Bot ---
  Order: ORD-20260712-0011 | Status: New | Total: $17.85
[OK] Bot order placed and response payload is correct
```
