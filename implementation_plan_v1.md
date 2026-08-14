# RestaurantBotPOC — Implementation Plan v1.0

**Companion to**: `frozen_architecture_v1.1.md`
**Scope calibration**: Right-sized for a local-business SaaS, not an enterprise platform. The security fundamentals below are non-negotiable regardless of scale — a cross-tenant data leak is just as bad at 10 tenants as at 10,000 — but the infrastructure used to get there is the cheapest thing that's actually correct. No Vault, no Kafka, no microservices, no multi-region. See "Scope calibration" at the end.

---

## Phase overview

7 phases total, matching `frozen_architecture_v1.1.md` §96–103. Nothing changes about the phase structure itself — this document adds the concrete work items inside each phase, and tracks status as we go.

| # | Phase | Status |
|---|---|---|
| 1 | Security + Multi-Tenant Isolation Foundation | **IN PROGRESS** |
| 2 | Extract Platform Core + Restaurant Module | Blocked — Phase 1 hard gate |
| 3 | Stabilize Platform Core | Not started |
| 4 | Integration Framework + Production Hardening | Not started |
| 5 | Healthcare Module | Not started |
| 6 | Legal Module | Not started |
| 7 | Salon Module | Not started |

**Hard gate** (frozen doc §96): no Phase 2+ work begins until every Phase 1 item below is closed and proven with tests.

---

## Phase 1 — Security + Multi-Tenant Isolation Foundation

Seven concrete work items, in execution order.

### 1a. Secrets & credential hygiene — IN PROGRESS
**What**: DB connection string, JWT signing secret, and bot API key were either committed to source control (`appsettings.json`, `appsettings.Development.json`) or sitting as a plaintext Cloud Run env var. Move all three into GCP Secret Manager; rotate all three values since they've been exposed either way.
**Done so far**: Secret Manager enabled on `nune-bots`; three secrets created (seeded with current values); Cloud Run runtime service account + GitHub deploy service account granted read access; `deploy.yml` and both `appsettings*.json` rewired to pull from Secret Manager instead of hardcoded values; committed and pushed; redeploy verification in progress.
**Remaining**: confirm the redeploy is healthy on the *unchanged* values (proves the wiring works), then generate and rotate all three to genuinely new values, redeploy again, verify login + DB access end to end.
**Cost note**: GCP Secret Manager — already native to the existing GCP project, near-zero cost at this request volume. No new vendor.

### 1b. Fail-closed tenant query filter
**What**: the EF Core global query filter currently reads `CurrentTenantId == null || TenantId == CurrentTenantId` — when tenant context is missing, it silently returns *every* tenant's rows instead of none. Flip it to deny-by-default. Any genuine need to query across tenants (a Platform Admin listing all tenants, a background housekeeping job) becomes an explicit, admin-gated `IgnoreQueryFilters()` call — never an accidental default.
**Why it's early in the list**: this bug, combined with 1c below, is a live exploitable cross-tenant IDOR today, not a theoretical risk.

### 1c. Per-tenant bot credentials (replaces the global bot API key)
**What**: a small `TenantBotCredential` table (TenantId, hashed key, status, rotated-at), reusing the existing `IPasswordHasher` pattern already in the codebase — no new crypto. The bot middleware resolves a credential to its owning tenant and sets `ITenantContext` as part of authenticating the request. This also fixes the cart/order bot routes that currently never establish tenant context at all, since credential resolution *is* tenant resolution.
**Replaces**: the single `restaurantbot-demo-key` shared across every tenant.

### 1d. Tenant status enforcement
**What**: `Tenant.Status` exists on the entity (defaults `"Active"`) but is never read anywhere in the Api/Application/Persistence layers today — suspension isn't stale-cached, it isn't checked at all. Add the check to `AuthorizeTenantAttribute` (JWT path) and the new bot-credential resolution (bot path); reject non-Active tenants. No caching layer needed at this volume — a single indexed lookup per request is cheap enough that adding cache-invalidation complexity would be solving a problem we don't have.

### 1e. Repository-level ownership assertions (defense in depth)
**What**: when a repository loads a resource by ID (cart item, order, menu item), assert `resource.TenantId == currentTenant` explicitly instead of relying solely on the EF global filter to have scoped it. Matches frozen doc §66 — no single mechanism is the security boundary.

### 1f. Adversarial test coverage
**What**: extend the existing Python suite (`Tests/test_bot_multitenancy.py`, `Tests/test_tenant_isolation.py`) — no new test framework. Add: cross-tenant cart/order ID access attempted with a valid-but-wrong-tenant bot key (should reject), and a suspended-tenant access attempt (should reject). These are exactly the cases that would have caught 1b/1c/1d if they'd existed before today.

### 1g. Test baseline verification
**What**: actually run `Tests/run_all_tests.py` end to end and record the real current pass/fail counts — stop carrying forward "108 tests" as an assumed fact rather than a checked one. This is also the formal Phase 1 exit criterion (frozen doc §97).

---

## Phase 2 — Extract Platform Core + Restaurant Module
*(frozen doc §98)* Refactor existing Restaurant code into `Modules.Restaurant`; extract shared tenancy/identity/authorization code into `Platform.*`. Define `IAIOrchestrator`, `IToolRegistry`, `IConversationContext`, `IPaymentService`, `INotificationService` as interfaces only — no implementations yet.

## Phase 3 — Stabilize Platform Core
*(§99)* Complete tenancy, identity, authorization, metering, billing, and workflow foundations in `Platform.*`.

## Phase 4 — Integration Framework + Production Hardening
*(§100)* First real payment provider integration (Stripe is the natural default for cost and local-business familiarity), a real notification provider, secrets/observability hardening, deployment pipeline maturity.

## Phase 5 — Healthcare Module
## Phase 6 — Legal Module
## Phase 7 — Salon Module
*(§101–103)* Unchanged from the frozen doc. No work starts here until there's real customer demand for that industry — frozen doc non-negotiable rule #7: don't build integrations before validating customer demand.

---

## Scope calibration for this project

Deliberately **not** doing, unless a real requirement forces it later:
- HashiCorp Vault or any third-party secrets vendor — GCP Secret Manager, already native to the existing infra.
- Kubernetes or microservices — modular monolith stays through at least Phase 4.
- A message broker (Kafka/RabbitMQ/etc.) — in-process domain events, per frozen doc §58.
- A dedicated vector database — pgvector, only once AI/knowledge work actually starts (not before).
- Preemptive caching — added only where a specific hot path needs it (the existing order/menu-item tenant-lookup cache is the model); tenant status enforcement in 1d deliberately skips caching for now.
