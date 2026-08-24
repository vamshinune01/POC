# RestaurantBotPOC API Reference

For frontend integration. Base URL (local): `http://localhost:5041`. Production: `https://restaurant-bot-api-3byupnc4yq-uc.a.run.app`. Swagger UI is available at `/swagger` on either.

## How every response is shaped

Almost every endpoint returns one of these wrappers (so the frontend can handle them generically):

```ts
// Single item
interface ApiResponse<T> {
  success: boolean;
  message: string;
  errors: string[];
  data: T | null;
}

// No payload, just an outcome
interface BaseResponse {
  success: boolean;
  message: string;
  errors: string[];
}

// Paged lists (Dashboard order queue)
interface PagedResponse<T> {
  success: boolean;
  data: T[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
}
```

JSON is camelCase. On failure, HTTP status is typically 400/401/403/404 and `success: false` with human-readable messages in `errors`.

## Authentication schemes (three, don't mix them up)

| Scheme | Header | Used by | Who it identifies |
|---|---|---|---|
| **JWT Bearer** | `Authorization: Bearer <token>` | Owner/admin/staff-facing APIs | A logged-in user (`POST /api/auth/login` issues the token) |
| **Bot API Key** | `X-Bot-Api-Key: <raw key>` | `/api/bot/*` only | A bot/voice/chat channel integration, not a human user |
| **None** | — | Guest customer flows (cart, checkout, OTP, menu browsing) | Nobody - these are intentionally anonymous, ownership is established by IDs in the request itself |

**Roles** (JWT-based, checked via `[Authorize(Roles=...)]` or `[AuthorizeTenant(Roles=...)]`): `Admin` (platform-wide), `RestaurantOwner` (their own tenant only), `Manager`, `Customer`.

Where an endpoint is marked **`AuthorizeTenant`**, the server always re-derives the tenant from the authenticated user's membership (or the resolved bot credential) — it never trusts a tenant ID the client sends. If your frontend is building requests, still send `tenantId` where the DTO asks for it (route/query/body), but don't expect it to override who the server thinks you are.

---

## 1. Auth

### `POST /api/auth/login`
**Auth:** none. **Purpose:** authenticates a restaurant owner/admin/manager and returns a JWT to use on every subsequent authenticated call.

Request:
```json
{ "email": "owner@example.com", "password": "..." }
```
Response `data`:
```json
{ "token": "<jwt>", "user": { "id": "guid", "username": "...", "email": "...", "role": { "id": "guid", "name": "RestaurantOwner" }, "tenantId": "guid|null" } }
```
Store `token`, send as `Authorization: Bearer <token>` on every owner/admin request. `tenantId` on the user tells you which restaurant this login owns (null for platform Admins, who aren't tied to one tenant).

---

## 2. Tenants (restaurants)

Base route: `/api/tenants`. All require a JWT (`Admin` or `RestaurantOwner`).

| Method & Path | Auth | Purpose |
|---|---|---|
| `POST /api/tenants` | `Admin` only | Onboards a new restaurant. Platform-only - owners can't self-serve create a tenant. |
| `GET /api/tenants` | `Admin` only | Lists **every** tenant on the platform. Never call this as an owner - it deliberately bypasses tenant isolation. |
| `GET /api/tenants/{id}` | Owner (own tenant) or Admin | Fetch one restaurant's profile. |
| `PUT /api/tenants/{id}` | Owner (own tenant) or Admin | Update restaurant profile/settings. |
| `DELETE /api/tenants/{id}` | Owner (own tenant) or Admin | Soft-deletes the restaurant. |

`CreateTenantRequest` / `UpdateTenantRequest` / `TenantResponse` fields: `name, slug, description?, phoneNumber, email, website?, addressLine1?, addressLine2?, city?, state?, postalCode?, country?, logoUrl?, bannerUrl?, pickupEnabled, pickupPreparationTimeMinutes, businessHoursJson?, taxPercentage, currency, timeZone?, status, isActive`.

`status` is a string (`Active`, `Suspended`, `Disabled`) — a suspended/disabled tenant is rejected at the API boundary for protected operations regardless of a still-valid JWT.

---

## 3. Bot credentials (for wiring up a chat/voice/WhatsApp channel)

These are **not** end-user login credentials — they're API keys that let an external bot/channel call the `/api/bot/*` endpoints on a tenant's behalf.

| Method & Path | Auth | Purpose |
|---|---|---|
| `POST /api/tenants/{tenantId}/bot-credentials` | JWT, Owner/Manager (own tenant) | Creates a bot credential scoped to this one tenant. **The raw key (`rawKey`) is returned once, in this response only** — store it immediately, it can't be retrieved again. |
| `GET /api/tenants/{tenantId}/bot-credentials` | JWT, Owner/Manager (own tenant) | Lists this tenant's credentials (metadata only, never the raw key). |
| `POST /api/tenants/{tenantId}/bot-credentials/{credentialId}/revoke` | JWT, Owner/Manager (own tenant) | Revokes a credential (e.g. if it leaked). |
| `POST /api/admin/bot-credentials/shared-gateway` | JWT, `Admin` only | Platform-level: creates a credential not bound to one tenant (used for something like a shared voice IVR line routed by dialed number). Not for tenant owners. |

Request body for creating: `{ "label": "My WhatsApp bot" }`. Response: `{ "id", "label", "rawKey" }`.

---

## 4. Menu management (restaurant owner side)

All under JWT `RestaurantOwner`, tenant-scoped. These are the CRUD screens for building out a restaurant's menu.

### Categories — `/api/menucategories`
| Method | Purpose |
|---|---|
| `POST` | Create category |
| `GET ?tenantId=` | List all categories for a restaurant |
| `GET /{id}` | Get one category |
| `PUT /{id}` | Update (body `Id` must match route `id`) |
| `DELETE /{id}` | Soft-delete (fails with 400 if it still has active menu items) |

Fields: `tenantId, name, description?, displayOrder, isActive`.

### Menu items — `/api/menuitems`
| Method | Purpose |
|---|---|
| `POST` | Create item |
| `GET ?tenantId=` | List all items for a restaurant |
| `GET /{id}` | Get one item |
| `GET /category/{categoryId}` | List items in one category |
| `PUT /{id}` | Update |
| `DELETE /{id}` | Soft-delete |

Fields: `tenantId, categoryId, name, description?, shortDescription?, price, preparationTimeMinutes, imageUrl?, calories?, isVegetarian, isVegan, isGlutenFree, isAvailable, displayOrder, spiceLevelIds[], addOnIds[]`. Response (`MenuItemDto`) expands `spiceLevelIds`/`addOnIds` into full `spiceLevels[]`/`addOns[]` objects.

### Add-ons — `/api/addons`
Same CRUD shape as categories. Fields: `tenantId, name, description?, price, isAvailable, displayOrder`. Delete fails with 400 if still referenced by a menu item.

### Spice levels — `/api/spicelevels`
Read-only (`GET`, `GET /{id}`), JWT required (any role). These are global, not per-tenant — a fixed reference list (Mild/Medium/Hot etc.).

---

## 5. Customer-facing menu browsing (guest, no auth)

### `GET /api/customer/menu?tenantId={id}&category={optional}`
**Auth:** none. Returns `{ categories: [...], menuItems: [...] }` for the storefront — active categories and available items only, optionally filtered to one category name.

---

## 6. Customer identity, OTP, cart, checkout (guest flow)

This is the flow a customer-facing web/mobile app drives end-to-end, all anonymous — ownership comes from the IDs the frontend threads through the sequence, not from a login.

### Typical sequence
1. `POST /api/customer` → create/get a `restaurantCustomerId`
2. `POST /api/customer/otp/send` then `POST /api/customer/otp/verify` → verify the phone number (**required** before cart/checkout will accept requests for that customer — you'll get a 400 "Phone verification required" otherwise)
3. `POST /api/cart/items` (repeat to add multiple items) → build the cart
4. `GET /api/cart/{restaurantCustomerId}` → show cart summary
5. `POST /api/orders/checkout` → place the order

### Customer
| Method & Path | Purpose |
|---|---|
| `POST /api/customer` | Create a customer profile. Body: `tenantId, firstName, lastName, phoneNumber, email`. |
| `GET /api/customer/{id}` | Fetch profile. |

### OTP — `/api/customer/otp`
| Method & Path | Purpose |
|---|---|
| `POST /send` | Body: `{ phoneNumber, tenantId }`. Sends an OTP code. |
| `POST /verify` | Body: `{ phoneNumber, tenantId, otpCode }`. Marks the phone verified for that tenant — required before cart/checkout. |

### Cart — `/api/cart`
| Method & Path | Purpose |
|---|---|
| `POST /items` | Add item. Body: `restaurantCustomerId, menuItemId, quantity, spiceLevelId?, addOnIds[], specialInstructions?`. |
| `GET /{restaurantCustomerId}` | Get cart (items + computed `subtotal`, `addOnsTotal`, `tax`, `total`). |
| `PUT /items/{cartItemId}` | Update quantity/options for one line. |
| `DELETE /items/{cartItemId}` | Remove one line. |
| `DELETE /{restaurantCustomerId}` | Clear the whole cart. |

### Orders — `/api/orders` (customer-facing subset, no auth)
| Method & Path | Purpose |
|---|---|
| `POST /checkout` | Places the order from the customer's cart. Body: `restaurantCustomerId, paymentMethod, pickupTime?, customerNotes?, cardNumber?, expiryDate?, cvv?` (mock payment processing - not a real payment gateway yet). Returns `{ orderId, orderNumber, totalAmount, orderStatus, paymentStatus, transactionId }`. |
| `GET /{orderId}` | Full order detail. |
| `GET /api/customer/{restaurantCustomerId}/orders` | All orders for one customer. |
| `POST /issues` | Report a problem with an order. Body: `orderId, phoneNumber, description`. |

`OrderDto` (what `GET /{orderId}` and the dashboard return) includes `orderStatus` as one of: `New, Accepted, Preparing, ReadyForPickup, Completed, Cancelled`.

---

## 7. Owner dashboard & order management (JWT, `RestaurantOwner`)

### Dashboard — `/api/dashboard/{tenantId}/...`
Ownership is double-checked here beyond the JWT role: the caller must actually have an active membership on `tenantId` (or be platform `Admin`) — a valid owner token for a *different* restaurant gets `403`.

| Method & Path | Purpose |
|---|---|
| `GET /{tenantId}/summary` | Today's snapshot: order counts by status, total sales, open/closed state. |
| `GET /{tenantId}/orders?status=&pageNumber=&pageSize=` | Paginated order queue, optionally filtered by status. |
| `GET /{tenantId}/orders/{orderId}` | Full order detail (customer, items, payment, status). |
| `GET /{tenantId}/sales/today` | Today's aggregated sales. |
| `GET /{tenantId}/sales?fromDate=&toDate=` | Sales report over a date range (defaults: last 30 days). |
| `PUT /{tenantId}/availability` | Body: `{ isOpen, closedMessage? }`. Toggles the restaurant open/closed — when closed, new checkouts are rejected with `closedMessage`. |
| `PUT /{tenantId}/orders/{orderId}/status` | Body: `{ status }`. Advances the order state machine (see valid transitions above). |

### Order management (alternate/legacy surface) — `/api/orders` (owner-scoped)
Overlaps with Dashboard for order status; kept for the owner-side order board.

| Method & Path | Purpose |
|---|---|
| `GET /pending?tenantId=` | All `New`-status orders. |
| `GET /manage/{id}` | Order detail. |
| `PUT /{id}/status` | Body: `{ status }`. Update status. |
| `GET /issues?tenantId=` | List reported customer issues for the restaurant. |
| `PUT /issues/{issueId}/resolve?tenantId=` | Mark an issue resolved. |

---

## 8. AI Bot integration — `/api/bot/*`

**Auth for every endpoint in this section:** `X-Bot-Api-Key: <raw key>` header (not JWT). This is the surface built for a chat/voice/WhatsApp bot channel — simplified payloads, natural-language-friendly (e.g. spice level and add-ons by *name*, not ID).

| Method & Path | Purpose |
|---|---|
| `POST /session/start` | Starts a bot session; creates the customer if new. Body: `{ tenantId? OR dialedPhoneNumber?, phoneNumber, channel }` — one of `tenantId`/`dialedPhoneNumber` is required depending on credential type (see below). Returns `{ restaurantCustomerId, sessionId, tenantId }`. |
| `GET /menu/{tenantId}` | Full menu, AI-friendly shape (categories → items → available spice levels/add-ons by name). |
| `GET /menu/{tenantId}/search?query=` | Keyword search over menu item names. |
| `POST /cart/add-item` | Body: `{ restaurantCustomerId, menuItemId, quantity, spiceLevelName?, addOnNames[]? }` — resolves names to IDs internally. |
| `GET /cart/{restaurantCustomerId}` | Simplified cart summary. |
| `PUT /cart/item/{cartItemId}` | Body: plain integer quantity. |
| `DELETE /cart/item/{cartItemId}` | Remove item. |
| `DELETE /cart/{restaurantCustomerId}/clear` | Clear cart. |
| `POST /order/place` | Body: `{ restaurantCustomerId, paymentMethod }`. Checks out the cart. |
| `GET /order/status/{orderNumber}?phoneNumber=` | Order status lookup (phone required if the bot credential is a shared-gateway one with no established tenant). |
| `GET /tenant/{tenantId}` | Restaurant details for FAQ-style bot answers (address, hours, open/closed). |
| `POST /converse` | **New.** AI orchestration entry point - see below. |

### On the two bot-credential types
- **Tenant-bound credential**: identifies one specific restaurant automatically. You still pass `tenantId` in bodies that ask for it, but the server cross-checks it against the credential rather than trusting it blindly.
- **Shared-gateway credential** (e.g. one phone system serving many restaurants): the server doesn't know the tenant yet. It's resolved via `dialedPhoneNumber` on `session/start`, or must be supplied directly where the endpoint allows it.

### `POST /api/bot/converse` (Phase 3 addition)
One conversational turn through the platform's AI-tool-invocation mechanism. Body:
```json
{ "tenantId": "guid (if shared-gateway credential)", "conversationId": "optional - omit to start a new conversation", "channel": "Chat", "message": "..." }
```
**Important for frontend integration:** this endpoint does **not** do natural-language understanding yet — no LLM provider is wired up. `message` must currently be either:
- a direct tool invocation: `{"tool":"search_menu","arguments":{"query":"biryani"}}` (also `add_to_cart`, `create_order` — same argument shapes as the REST endpoints above), or
- anything else, which returns the list of available tools rather than attempting to interpret it.

Response: `{ conversationId, message, conversationEnded }` where `message` is itself a JSON string (`{"success": true/false, "data"/"message": ...}`) from whichever tool ran. If you're building a real chat UI against this today, plan to either send structured tool calls yourself, or wait — this is a scaffold a real NLU layer will sit in front of later, per the project's architecture docs (no AI provider has been selected yet).

---

## 9. Health

| Method & Path | Purpose |
|---|---|
| `GET /health` | Simple `{ status: "Healthy" }`. |
| `GET /health/live` | Liveness (process is up). |
| `GET /health/ready` | Readiness — actually checks DB connectivity, so `200` here means the database is reachable. |
| `GET /` | Root sanity check, returns a plain string. |

---

## Quick reference: which endpoints need which auth

| Auth | Controllers |
|---|---|
| None (anonymous) | Customer, CustomerMenu, Otp, Cart, Order (customer subset), Health, Root |
| JWT — any authenticated role | SpiceLevel (read) |
| JWT — `RestaurantOwner`/`Manager`, tenant-scoped | Dashboard, OrderManagement, MenuCategory, MenuItem, AddOn, BotCredential |
| JWT — `Admin` or `RestaurantOwner` (mixed per-action) | Tenant |
| JWT — `Admin` only | `POST/GET /api/tenants` (create/list-all), AdminBotCredential |
| `X-Bot-Api-Key` | everything under `/api/bot/*` |

## A note on data model IDs your frontend will need to carry around

- `tenantId` — which restaurant. Nearly everything is scoped by this.
- `restaurantCustomerId` — the guest customer identity (from `POST /api/customer` or bot `session/start`). Cart and orders hang off this.
- `menuItemId`, `categoryId`, `spiceLevelId`/`spiceLevelName`, `addOnId`/`addOnName` — menu composition.
- `cartItemId` — one line in a cart, for update/remove.
- `orderId` / `orderNumber` — `orderId` (GUID) for detail lookups, `orderNumber` (human-readable) for customer-facing status checks.
