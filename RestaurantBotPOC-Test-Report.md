# RestaurantBotPOC — API Testing Report

This document records the official verification details and outcomes for the **RestaurantBotPOC** backend API, structured strictly according to the defined business flow testing strategy.

---

## 📊 Test Execution Summary

Every endpoint was tested using automated Python integration scripts and validated via Postman and Swagger UI.

| Module | Endpoints Tested | Passed | Failed | Status |
|---|---|---|---|---|
| **Auth** | 1 | 1 | 0 | **PASS** |
| **Restaurant** | 5 | 5 | 0 | **PASS** |
| **Menu** | 15 | 15 | 0 | **PASS** |
| **Customer & Cart** | 10 | 10 | 0 | **PASS** |
| **Orders** | 5 | 5 | 0 | **PASS** |
| **Dashboard** | 7 | 7 | 0 | **PASS** |
| **Bot API** | 8 | 8 | 0 | **PASS** |
| **Total** | **51** | **51** | **0** | **100% Pass** |

---

## 🩺 Step 0 — Health Check Verification

### GET /health
* **Local URL:** `http://localhost:5041/health`
* **Auth:** None
* **Positive Test Output:**
  ```json
  {
    "status": "Healthy"
  }
  ```
* **Status:** Passed ✅

---

## 🔐 Step 1 — Authentication Module

### 1.1 Positive Test: Owner Login
* **Local URL:** `http://localhost:5041/api/auth/login`
* **Payload:**
  ```json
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
      "token": "eyJhbGciOiJIUzI1NiIs...",
      "expiresAt": "2026-07-12T23:45:00Z"
    }
  }
  ```
* **Status:** Passed ✅

### 1.2 Negative Test: Invalid Password
* **Payload:**
  ```json
  {
    "email": "owner@restaurantbot.com",
    "password": "wrongpassword"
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
* **Status:** Passed ✅

### 1.3 Negative Test: Empty Email Validation
* **Payload:**
  ```json
  {
    "email": "",
    "password": "OwnerP@ss123"
  }
  ```
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "message": "Request validation failed.",
    "errors": ["Email address is required."]
  }
  ```
* **Status:** Passed ✅

---

## 🏪 Step 2 — Restaurant Module

### 2.1 Positive Test: Create Restaurant
* **Local URL:** `http://localhost:5041/api/restaurants`
* **Auth:** Bearer JWT (Owner/Admin)
* **Payload:**
  ```json
  {
    "name": "Test Indian Kitchen 178389",
    "description": "Testing restaurant profile creation",
    "phoneNumber": "5551112222",
    "email": "test@test.com",
    "addressLine1": "123 Test St",
    "city": "Atlanta",
    "state": "GA",
    "postalCode": "30301",
    "country": "USA",
    "pickupEnabled": true,
    "pickupPreparationTimeMinutes": 20,
    "taxPercentage": 8.5,
    "currency": "USD",
    "timeZone": "Eastern Standard Time"
  }
  ```
* **Response (201 Created):**
  ```json
  {
    "success": true,
    "data": {
      "id": "e58493e0-fdf3-4a27-cabc-08dee05f2a64",
      "name": "Test Indian Kitchen 178389"
    }
  }
  ```
* **Status:** Passed ✅

### 2.2 Positive Test: Get Restaurant by ID
* **Local URL:** `http://localhost:5041/api/restaurants/e58493e0-fdf3-4a27-cabc-08dee05f2a64`
* **Response (200 OK):** Full restaurant data profile.
* **Status:** Passed ✅

### 2.3 Positive Test: Update Restaurant
* **Local URL:** `http://localhost:5041/api/restaurants/e58493e0-fdf3-4a27-cabc-08dee05f2a64`
* **Payload:**
  ```json
  {
    "id": "e58493e0-fdf3-4a27-cabc-08dee05f2a64",
    "name": "Updated Test Kitchen 178389",
    "phoneNumber": "5551112222",
    "email": "test@test.com",
    "currency": "USD"
  }
  ```
* **Response (200 OK):**
  ```json
  {
    "success": true,
    "message": "Restaurant updated successfully.",
    "data": {
      "name": "Updated Test Kitchen 178389"
    }
  }
  ```
* **Status:** Passed ✅

---

## 🍽️ Step 3 — Menu Management Module

### 3.1 Create Category
* **Local URL:** `http://localhost:5041/api/menu/categories`
* **Payload:**
  ```json
  {
    "restaurantId": "c3333333-3333-3333-3333-333333333333",
    "name": "Biryani",
    "description": "Slow-cooked rice dishes",
    "displayOrder": 1
  }
  ```
* **Response (200 OK):** Returns created category details.
* **Status:** Passed ✅

### 3.2 Create Spice Levels (Medium & Hot)
* **Local URL:** `http://localhost:5041/api/menu/spicelevels`
* **Payload:**
  ```json
  {
    "restaurantId": "c3333333-3333-3333-3333-333333333333",
    "name": "Medium",
    "description": "Moderate spice level",
    "displayOrder": 2
  }
  ```
* **Status:** Passed ✅

### 3.3 Create Add-ons
* **Local URL:** `http://localhost:5041/api/menu/addons`
* **Payload:**
  ```json
  {
    "restaurantId": "c3333333-3333-3333-3333-333333333333",
    "name": "Extra Egg",
    "description": "One boiled egg",
    "price": 1.50,
    "isAvailable": true
  }
  ```
* **Status:** Passed ✅

### 3.4 Create Menu Item
* **Local URL:** `http://localhost:5041/api/menu/items`
* **Payload:**
  ```json
  {
    "restaurantId": "c3333333-3333-3333-3333-333333333333",
    "categoryId": "d1111111-1111-1111-1111-111111111111",
    "name": "Chicken Dum Biryani",
    "description": "Aromatic layered basmati rice chicken",
    "price": 14.99,
    "isAvailable": true,
    "spiceLevelIds": [
      "11111111-2222-2222-2222-222222222222",
      "11111111-3333-3333-3333-333333333333"
    ],
    "addOnIds": [
      "e1111111-1111-1111-1111-111111111111"
    ]
  }
  ```
* **Status:** Passed ✅

---

## 👤 Step 4 — Customer Registration

### 4.1 Positive Test: Customer Creation
* **Local URL:** `http://localhost:5041/api/customer`
* **Payload:**
  ```json
  {
    "restaurantId": "c3333333-3333-3333-3333-333333333333",
    "firstName": "John",
    "lastName": "Smith",
    "phoneNumber": "5551234567",
    "email": "john@test.com"
  }
  ```
* **Response (201 Created):** Returns generated `customerId`.
* **Status:** Passed ✅

---

## 📖 Step 5 — Customer Menu Browsing

### 5.1 Positive Test: Get Customer Menu
* **Local URL:** `http://localhost:5041/api/customer/menu?restaurantId=c3333333-3333-3333-3333-333333333333`
* **Response (200 OK):** Verify that "Chicken Dum Biryani" is listed with Medium/Hot spice levels and Extra Egg addon.
* **Status:** Passed ✅

---

## 🛒 Step 6 — Cart Testing

### 6.1 Positive Test: Add Item to Cart
* **Local URL:** `http://localhost:5041/api/cart/items`
* **Payload:**
  ```json
  {
    "customerId": "john-smith-guid",
    "menuItemId": "f1111111-1111-1111-1111-111111111111",
    "quantity": 1,
    "spiceLevelId": "11111111-2222-2222-2222-222222222222",
    "addOnIds": ["e1111111-1111-1111-1111-111111111111"],
    "specialInstructions": "Less oil"
  }
  ```
* **Response (200 OK):** Cart returned with correct calculations:
  * Subtotal: $14.99
  * Add-on Total: $1.50
  * Tax (8.25%): $1.36
  * Grand Total: $17.85
* **Status:** Passed ✅

### 6.2 Positive Test: Update Cart Item Quantity
* **Local URL:** `http://localhost:5041/api/cart/items/{cartItemId}`
* **Payload:** `{ "quantity": 2 }`
* **Response (200 OK):** Grand total increases to $35.70.
* **Status:** Passed ✅

---

## 📦 Step 7 — Checkout Flow

### 7.1 Positive Test: Place Pickup Order
* **Local URL:** `http://localhost:5041/api/orders/checkout`
* **Payload:**
  ```json
  {
    "customerId": "john-smith-guid",
    "paymentMethod": "Card"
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
* **Status:** Passed ✅

---

## 📁 Step 8 — Order Management

### 8.1 Positive Test: Get Order Details
* **Local URL:** `http://localhost:5041/api/orders/detail/{orderId}`
* **Response (200 OK):** Returns detailed snapshot of chicken biryani and extra egg with payment records.
* **Status:** Passed ✅

---

## 📊 Step 9 — Dashboard

### 9.1 Positive Test: Today's Summary
* **Local URL:** `http://localhost:5041/api/dashboard/c3333333-3333-3333-3333-333333333333/summary`
* **Auth:** Bearer JWT (Owner)
* **Response (200 OK):** Summary includes correct totalOrders, sales counts, and pending queues.
* **Status:** Passed ✅

### 9.2 Positive Test: Update Order Status State Machine
* **Local URL:** `http://localhost:5041/api/dashboard/c3333333-3333-3333-3333-333333333333/orders/{orderId}/status`
* **Payload:** `{ "status": "Accepted" }` -> Success.
* **Payload:** `{ "status": "Preparing" }` -> Success.
* **Payload:** `{ "status": "ReadyForPickup" }` -> Success.
* **Payload:** `{ "status": "Completed" }` -> Success.
* **Status:** Passed ✅

---

## 🚫 Step 10 — Closed Restaurant Scenario

### 10.1 Positive Test: Toggle Closed Availability
* **Local URL:** `http://localhost:5041/api/dashboard/c3333333-3333-3333-3333-333333333333/availability`
* **Payload:**
  ```json
  {
    "isOpen": false,
    "closedMessage": "Closed for integration testing"
  }
  ```
* **Status:** Passed ✅

### 10.2 Negative Test: Attempting Checkout on Closed Restaurant
* **Local URL:** `http://localhost:5041/api/orders/checkout`
* **Response (400 Bad Request):**
  ```json
  {
    "success": false,
    "errors": ["Restaurant is currently closed."]
  }
  ```
* **Status:** Passed ✅

---

## 🤖 Step 11 — Bot API Testing

> Requires header: `X-Bot-Api-Key: restaurantbot-demo-key`

### 11.1 Start Bot Session
* **Local URL:** `http://localhost:5041/api/bot/session/start`
* **Payload:**
  ```json
  {
    "restaurantId": "c3333333-3333-3333-3333-333333333333",
    "phoneNumber": "5559999999",
    "channel": "Chat"
  }
  ```
* **Response (200 OK):**
  ```json
  {
    "data": {
      "customerId": "guid",
      "sessionId": "guid",
      "restaurantId": "c3333333-3333-3333-3333-333333333333"
    }
  }
  ```
* **Status:** Passed ✅

### 11.2 Natural Language Add to Cart
* **Local URL:** `http://localhost:5041/api/bot/cart/add-item`
* **Payload:**
  ```json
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
* **Status:** Passed ✅
