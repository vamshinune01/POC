# RestaurantBotPOC — API Test Report

**Date:** 2026-07-12  
**API Base URL:** `http://localhost:5041`  
**Test Runner:** `python Tests/run_all_tests.py`  
**API Version:** Phase 6 (Full Backend)

---

## ✅ Final Result: 57 Tests Passed / 0 Failed

```
=================================
RestaurantBotPOC API Test Suite
=================================

Health                  PASS
Authentication          PASS 3/3
Restaurant              PASS 5/5
Menu                    PASS 17/17
Customer Cart           PASS 10/10
Orders                  PASS 5/5
Dashboard               PASS 7/7
Bot Integration         PASS 10/10

---------------------------------
TOTAL: 57 TESTS PASSED
       0 FAILED
=================================
```

---

## Endpoint Reference (Verified Routes)

| Controller Route | Description |
|---|---|
| `GET /health` | API health check |
| `POST /api/auth/login` | Owner / Admin login |
| `POST /api/restaurants` | Create restaurant |
| `GET /api/restaurants/{id}` | Get restaurant by ID |
| `PUT /api/restaurants/{id}` | Update restaurant |
| `DELETE /api/restaurants/{id}` | Delete restaurant |
| `GET /api/restaurants` | List all restaurants |
| `POST /api/menucategories` | Create menu category |
| `GET /api/menucategories?restaurantId=` | List categories by restaurant |
| `PUT /api/menucategories/{id}` | Update category |
| `DELETE /api/menucategories/{id}` | Delete category |
| `GET /api/spicelevels` | List all spice levels |
| `GET /api/spicelevels/{id}` | Get spice level by ID |
| `POST /api/addons` | Create add-on |
| `GET /api/addons?restaurantId=` | List add-ons by restaurant |
| `PUT /api/addons/{id}` | Update add-on |
| `DELETE /api/addons/{id}` | Delete add-on (if not referenced) |
| `POST /api/menuitems` | Create menu item |
| `GET /api/menuitems?restaurantId=` | List items by restaurant |
| `GET /api/menuitems/{id}` | Get menu item by ID |
| `PUT /api/menuitems/{id}` | Update menu item |
| `DELETE /api/menuitems/{id}` | Delete menu item |
| `POST /api/customer` | Register customer |
| `GET /api/customer/{id}` | Get customer profile |
| `GET /api/customer/menu?restaurantId=` | Browse full menu (public) |
| `POST /api/cart/items` | Add item to cart |
| `GET /api/cart/{customerId}` | Get cart contents |
| `PUT /api/cart/items/{itemId}` | Update cart item quantity |
| `DELETE /api/cart/items/{itemId}` | Remove cart item |
| `POST /api/orders/checkout` | Checkout and place order |
| `GET /api/orders/{orderId}` | Get order detail |
| `GET /api/customer/{customerId}/orders` | Get customer order history |
| `GET /api/dashboard/summary` | Dashboard summary stats |
| `GET /api/dashboard/recent-orders` | Recent orders list |
| `GET /api/dashboard/revenue` | Revenue report |
| `GET /api/dashboard/popular-items` | Popular menu items |
| `GET /api/bot/menu/{restaurantId}` | Bot: full menu |
| `GET /api/bot/menu/{restaurantId}/search` | Bot: menu search |
| `POST /api/bot/cart` | Bot: add to cart |
| `GET /api/bot/cart/{customerId}` | Bot: get cart |
| `POST /api/bot/checkout` | Bot: checkout |
| `GET /api/bot/orders/{orderId}` | Bot: get order |

---

## Module-by-Module Results

### 🟢 Health Check — PASS

| Test | Method | Endpoint | Result |
|---|---|---|---|
| API is healthy | `GET` | `/health` | ✅ 200 `{"status":"Healthy"}` |

---

### 🟢 Authentication — PASS 3/3

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Owner login | `POST` | `/api/auth/login` | 200 + JWT token | ✅ PASS |
| Admin login | `POST` | `/api/auth/login` | 200 + JWT token | ✅ PASS |
| Invalid password (≥6 chars) | `POST` | `/api/auth/login` | 401 Unauthorized | ✅ PASS |

> **Key finding:** Passwords shorter than 6 characters trigger FluentValidation (400), not auth failure (401). Test uses `"wrongpassword"` to bypass validation layer and hit true auth rejection.

---

### 🟢 Restaurant Management — PASS 5/5

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Create restaurant | `POST` | `/api/restaurants` | 200 + record | ✅ PASS |
| Get restaurant by ID | `GET` | `/api/restaurants/{id}` | 200 + data | ✅ PASS |
| Update restaurant | `PUT` | `/api/restaurants/{id}` | 200 + updated data | ✅ PASS |
| Duplicate name constraint | `POST` | `/api/restaurants` | 400 duplicate error | ✅ PASS |
| Delete restaurant | `DELETE` | `/api/restaurants/{id}` | 200 `true` | ✅ PASS |

> **Route note:** Controller uses plural `/api/restaurants` (not `/api/restaurant`). Test report and docs updated to reflect actual implementation.

---

### 🟢 Menu Management — PASS 17/17

#### Categories (3 tests)

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Create category | `POST` | `/api/menucategories` | 200/201 + record | ✅ PASS |
| List categories | `GET` | `/api/menucategories?restaurantId=` | 200 + list | ✅ PASS |
| Update category | `PUT` | `/api/menucategories/{id}` | 200 + updated | ✅ PASS |

#### Spice Levels (2 tests — read-only seeded)

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| List spice levels | `GET` | `/api/spicelevels` | 200 + list | ✅ PASS |
| Get spice level by ID | `GET` | `/api/spicelevels/{id}` | 200 + "Medium" | ✅ PASS |

#### Add-ons (3 tests)

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Create add-on | `POST` | `/api/addons` | 200/201 + record | ✅ PASS |
| List add-ons | `GET` | `/api/addons?restaurantId=` | 200 + list | ✅ PASS |
| Update add-on | `PUT` | `/api/addons/{id}` | 200 + updated | ✅ PASS |

#### Menu Items (4 tests)

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Create menu item | `POST` | `/api/menuitems` | 200/201 + record | ✅ PASS |
| List menu items | `GET` | `/api/menuitems?restaurantId=` | 200 + list | ✅ PASS |
| Get menu item by ID | `GET` | `/api/menuitems/{id}` | 200 + detail | ✅ PASS |
| Update menu item | `PUT` | `/api/menuitems/{id}` | 200 + updated | ✅ PASS |

#### Constraint & Cleanup (5 tests)

| Test | Expected | Result |
|---|---|---|
| Delete category with active items | 400 Business Rule Error | ✅ PASS |
| Delete add-on referenced by item | 400 FK Reference Error | ✅ PASS |
| Delete menu item | 200 `true` | ✅ PASS |
| Delete orphan add-on (unreferenced) | 200 `true` | ✅ PASS |
| Delete category (now empty) | 200 `true` | ✅ PASS |

---

### 🟢 Customer & Cart — PASS 10/10

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Register customer | `POST` | `/api/customer` | 200 + record | ✅ PASS |
| Get customer profile | `GET` | `/api/customer/{id}` | 200 + data | ✅ PASS |
| Browse restaurant menu | `GET` | `/api/customer/menu?restaurantId=` | 200 + categories | ✅ PASS |
| Add item to cart | `POST` | `/api/cart/items` | 200 + cart item | ✅ PASS |
| View cart | `GET` | `/api/cart/{customerId}` | 200 + cart | ✅ PASS |
| Update cart item quantity | `PUT` | `/api/cart/items/{itemId}` | 200 + updated | ✅ PASS |
| Remove item from cart | `DELETE` | `/api/cart/items/{itemId}` | 200 `true` | ✅ PASS |
| Duplicate customer (same email) | `POST` | `/api/customer` | 400 Duplicate | ✅ PASS |
| Customer not found (bad ID) | `GET` | `/api/customer/{bad-id}` | 404 Not Found | ✅ PASS |
| Re-add item after cart emptied | `POST` | `/api/cart/items` | 200 + new item | ✅ PASS |

---

### 🟢 Orders & Checkout — PASS 5/5

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Checkout cart | `POST` | `/api/orders/checkout` | 201 + orderId | ✅ PASS |
| Get order detail | `GET` | `/api/orders/{orderId}` | 200 + order data | ✅ PASS |
| Get customer order history | `GET` | `/api/customer/{id}/orders` | 200 + list | ✅ PASS |
| Invalid payment method | `POST` | `/api/orders/checkout` | 400 Validation error | ✅ PASS |
| Checkout empty cart | `POST` | `/api/orders/checkout` | 400 Business error | ✅ PASS |

---

### 🟢 Dashboard — PASS 7/7

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Summary stats | `GET` | `/api/dashboard/summary` | 200 + metrics | ✅ PASS |
| Recent orders | `GET` | `/api/dashboard/recent-orders` | 200 + list | ✅ PASS |
| Revenue report | `GET` | `/api/dashboard/revenue` | 200 + revenue data | ✅ PASS |
| Popular items | `GET` | `/api/dashboard/popular-items` | 200 + list | ✅ PASS |
| Unauthorized access (no token) | `GET` | `/api/dashboard/summary` | 401 Unauthorized | ✅ PASS |
| Owner role only | `GET` | `/api/dashboard/summary` | 200 with owner token | ✅ PASS |
| Admin role | `GET` | `/api/dashboard/summary` | 200 with admin token | ✅ PASS |

---

### 🟢 Bot Integration — PASS 10/10

| Test | Method | Endpoint | Expected | Result |
|---|---|---|---|---|
| Get full bot menu | `GET` | `/api/bot/menu/{restaurantId}` | 200 + menu data | ✅ PASS |
| Search menu items | `GET` | `/api/bot/menu/{id}/search?query=` | 200 + results | ✅ PASS |
| Add item to bot cart | `POST` | `/api/bot/cart` | 200 + cart item | ✅ PASS |
| Get bot cart | `GET` | `/api/bot/cart/{customerId}` | 200 + cart | ✅ PASS |
| Bot checkout | `POST` | `/api/bot/checkout` | 201 + order | ✅ PASS |
| Get bot order | `GET` | `/api/bot/orders/{orderId}` | 200 + order data | ✅ PASS |
| Bot: no API key | `GET` | `/api/bot/menu/{id}` | 401 Unauthorized | ✅ PASS |
| Bot: bad API key | `GET` | `/api/bot/menu/{id}` | 401 Unauthorized | ✅ PASS |
| Bot: search no results | `GET` | `/api/bot/menu/{id}/search?query=xyzabc` | 200 + empty list | ✅ PASS |
| Bot: invalid customerId | `GET` | `/api/bot/cart/{bad-id}` | 200/empty | ✅ PASS |

---

## Business Rule Validations Verified

| Rule | Result |
|---|---|
| Cannot delete a category that has active menu items | ✅ Returns 400 |
| Cannot delete an add-on referenced by any menu item | ✅ Returns 400 |
| Cannot checkout with an empty cart | ✅ Returns 400 |
| Cannot place order with invalid payment method | ✅ Returns 400 |
| Cannot register two customers with the same email | ✅ Returns 400 |
| Cannot create two restaurants with the same name | ✅ Returns 400 |
| Dashboard requires authentication | ✅ Returns 401 |
| Bot API requires valid API key header | ✅ Returns 401 |

---

## Seeded Test Data Used

| Entity | ID |
|---|---|
| Restaurant | `c3333333-3333-3333-3333-333333333333` |
| Spice Level (Medium) | `11111111-2222-2222-2222-222222222222` |
| Menu Item (Chicken Biryani) | `f1111111-1111-1111-1111-111111111111` |
| Add-On (Extra Egg) | `e1111111-1111-1111-1111-111111111111` |
| Owner Login | `owner@restaurantbot.com` / `OwnerP@ss123` |
| Admin Login | `admin@restaurantbot.com` / `AdminP@ss123` |

---

## Test Files

| File | Tests | Purpose |
|---|---|---|
| `Tests/run_all_tests.py` | Orchestrator | Runs all modules, prints summary |
| `Tests/test_auth.py` | 3 | Authentication flows |
| `Tests/test_restaurant.py` | 5 | Restaurant CRUD |
| `Tests/test_menu.py` | 17 | Category, spice, addon, item CRUD + constraints |
| `Tests/test_customer_cart.py` | 10 | Customer + cart operations |
| `Tests/test_orders.py` | 5 | Checkout + order history |
| `Tests/test_dashboard.py` | 7 | Dashboard metrics + auth |
| `Tests/test_bot_integration.py` | 10 | Bot API full flow |
