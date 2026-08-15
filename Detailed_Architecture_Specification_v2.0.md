# Multi-Tenant AI SaaS — Detailed Architecture Specification v2.0

**Purpose:** Concrete technical specification of the eight logical layers, contracts, dependency rules, module boundaries, data boundaries, integration boundaries, workflows, AI orchestration, security, and extension model.

---

## 1. How to Use This Specification

This document is the technical companion to the Frozen Architecture.

A coding agent must follow this sequence:

1. Read the Frozen Architecture.
2. Read the relevant section of this document.
3. Read the active implementation phase specification.
4. Inspect existing code before changing it.
5. Change only the layers and modules permitted by the active phase.
6. Run required tests.
7. Report deviations instead of silently redesigning the architecture.

If an implementation appears to require violating a rule, stop and raise an architecture decision.

---

# 2. Layer Model

## Layer 1 — Client / Channel

### Responsibility

User-facing communication channels.

Examples:

- Web;
- mobile;
- admin portal;
- website widget;
- voice;
- SMS;
- WhatsApp;
- direct API.

### May know

- API URLs;
- authentication mechanisms;
- presentation DTOs;
- channel-specific session state.

### Must not know

- database schema;
- EF entities;
- Stripe SDK;
- tenant database queries;
- industry business rules.

---

# 3. Layer 2 — API / Entry

## Responsibility

Controlled request entry.

Responsibilities:

- authentication;
- tenant resolution;
- authorization handoff;
- validation;
- rate limiting;
- correlation IDs;
- API versioning;
- routing;
- request/response translation.

### Tenant resolution

Possible sources:

- authenticated JWT claims;
- tenant-bound credential;
- verified resource ownership;
- trusted phone/endpoint mapping;
- integration credential.

Client-supplied `TenantId` is never authoritative.

### API rule

Controllers are thin.

```text
Controller
 -> application contract
 -> business service
```

A controller must not:

- query EF directly;
- calculate business rules;
- select payment provider;
- decide whether a customer is allowed to see a resource.

---

# 4. Layer 3 — Platform Core

Platform Core is divided conceptually into bounded capabilities.

## 4.1 Tenancy

Owns:

- Tenant;
- tenant status;
- tenant configuration;
- industry identifier;
- tenant feature flags;
- tenant memberships.

### IndustryId

Use a controlled string or registry key, not a compiled enum, so a new industry does not require a platform redeployment merely to add an identifier.

---

## 4.2 Identity

Use the existing ASP.NET Core Identity foundation.

Do not replace it simply because integrations are being added.

Identity is not the integration mechanism.

---

## 4.3 Authorization

Authorization must be tenant-aware.

A permission evaluation should conceptually be:

```text
subject
+
tenant
+
resource
+
action
=
allow/deny
```

---

## 4.4 Configuration

Separate:

- platform configuration;
- tenant configuration;
- industry configuration;
- integration configuration.

Secrets are never ordinary configuration values.

---

## 4.5 Metering

Metering records usage facts.

It does not decide subscription price.

Example:

```text
UsageEvent
{
  TenantId,
  MetricType,
  Quantity,
  Timestamp,
  CorrelationId,
  Metadata
}
```

---

## 4.6 Billing

Billing consumes metering records and pricing configuration.

It produces:

- invoice lines;
- invoices;
- billing periods;
- balances.

Billing must not depend on Restaurant-specific concepts.

---

## 4.7 AI Orchestration

AI orchestration owns:

- provider abstraction;
- conversation context;
- tool selection;
- prompt configuration;
- safety/validation hooks;
- tool invocation;
- result normalization.

The orchestrator does not own industry data.

---

## 4.8 Notifications

Platform-level notification contracts.

Example:

```text
INotificationService.Send(...)
```

Provider-specific code remains in Integration.

---

## 4.9 Audit

Central audit contract.

Example:

```text
IAuditService.Record(...)
```

Audit should be usable by every module without importing another module.

---

## 4.10 Payment Abstraction

Platform Core owns:

```text
IPaymentService
```

It owns the abstraction, not Stripe/Clover implementation.

---

# 5. Layer 4 — Workflow / Rules

The workflow system has two levels.

## 5.1 Generic engine

Platform Core owns:

- workflow execution;
- conditions;
- actions;
- scheduling;
- retries;
- approval infrastructure;
- workflow versioning.

## 5.2 Industry workflow definitions

Industry modules own:

- states;
- business transitions;
- domain events;
- industry-specific actions;
- validation rules.

Example:

```text
RestaurantOrderWorkflow
HealthcareAppointmentWorkflow
LegalMatterWorkflow
SalonAppointmentWorkflow
```

Tenant customization should use configuration and rules before custom code.

---

# 6. Layer 5 — Industry Modules

Every module has a consistent internal shape.

Recommended:

```text
Modules/
  Restaurant/
    Domain/
    Application/
    Contracts/
    Infrastructure/
    Persistence/
    Workflows/
    AI/
    Configuration/
```

The exact folders may vary, but the ownership rules do not.

---

# 7. Industry Module Contract

Each module exposes only intentional application contracts.

Example:

```text
IOrderService
IReservationService
ICustomerService
```

The contracts return DTOs or domain-specific result types, not EF entities.

---

# 8. Restaurant Module Specification

The Restaurant module owns:

### Domain

- Restaurant;
- Location;
- Menu;
- Category;
- Product;
- Modifier;
- RestaurantCustomer;
- Cart;
- CartItem;
- Order;
- OrderItem;
- Reservation;
- Kitchen workflow.

### Application

- order creation;
- cart operations;
- menu operations;
- reservation operations;
- restaurant customer operations.

### AI contracts

Examples:

```text
SearchMenu
GetMenuItem
CreateCart
AddToCart
CreateOrder
GetOrderStatus
CreateReservation
```

### Dependencies

Restaurant may consume:

- tenant context;
- authorization;
- payment abstraction;
- notifications;
- audit;
- metering;
- AI orchestration;
- workflow engine.

Restaurant may not consume:

- Healthcare repositories;
- Legal services;
- Salon repositories;
- payment provider SDKs.

---

# 9. Healthcare Module Specification

Potential domain:

- Clinic;
- Provider;
- Patient;
- Appointment;
- Service;
- Schedule;
- communication record.

The Healthcare module owns healthcare-specific authorization decisions and compliance-sensitive behavior.

The platform must remain ignorant of clinical concepts.

---

# 10. Legal Module Specification

Potential domain:

- Law firm;
- Lawyer;
- Client;
- Matter/case;
- appointment;
- task;
- document;
- intake.

Legal workflows remain inside Legal.

Attorney-client confidentiality must influence storage, access control, audit, and integration design.

---

# 11. Salon Module Specification

Potential domain:

- Salon;
- staff;
- customer;
- service;
- appointment;
- schedule;
- package.

Salon uses common Platform services without leaking salon concepts into Platform Core.

---

# 12. Layer 6 — Integration

Integration has four major categories.

1. External business systems.
2. Payment providers.
3. Notification providers.
4. AI providers.

Each uses an abstraction and adapter.

---

# 13. External System Adapter Contract

Generic shape:

```text
IExternalSystemAdapter
  GetCustomer(...)
  GetRecord(...)
  CreateRecord(...)
  UpdateRecord(...)
```

Prefer industry-specific contracts over one giant universal interface.

For example:

```text
IAppointmentProvider
ICustomerProvider
IOrderProvider
```

This prevents adapters from becoming generic business blobs.

---

# 14. Adapter Rules

An adapter:

- authenticates to the provider;
- maps request models;
- calls provider API;
- maps provider response;
- normalizes provider errors;
- handles provider-specific pagination;
- respects provider rate limits.

An adapter does not:

- decide whether an appointment is allowed;
- determine medical suitability;
- determine legal conflict policy;
- calculate restaurant business discounts unless that is explicitly the external provider's translation responsibility.

---

# 15. Integration Selection

Tenant configuration selects the provider.

Conceptually:

```text
Tenant
  IntegrationProfile
      ProviderType
      CredentialReference
      Settings
```

A provider registry resolves the adapter.

The industry module should depend on the abstraction.

---

# 16. Payment Integration Specification

## Interface

```text
IPaymentService
  CreatePayment(...)
  RefundPayment(...)
  GetPaymentStatus(...)
  CancelPayment(...)
```

Provider adapters:

```text
StripePaymentAdapter
CloverPaymentAdapter
SquarePaymentAdapter
```

### Webhooks

Payment provider webhooks must be:

- signature verified;
- idempotent;
- correlated to tenant/provider transaction;
- audited;
- prevented from becoming a cross-tenant write path.

Never trust a webhook merely because it contains a tenant ID.

---

# 17. Payment Data Ownership

Platform stores transaction metadata.

Provider owns sensitive payment instrument data.

Never store:

- PAN/card number;
- CVV;
- raw bank credentials.

Provider tokens must be handled according to provider requirements and stored as secrets/references where applicable.

---

# 18. Notification Integration

Abstraction:

```text
INotificationService
```

Adapters may include:

```text
Twilio
SendGrid
other provider
```

Notification templates may be tenant configurable, while provider-specific transport remains in Integration.

---

# 19. AI Provider Integration

AI provider SDKs belong in Integration.

The Platform AI layer uses a provider-neutral abstraction.

Example:

```text
IAIProvider
GenerateResponse(...)
GenerateEmbedding(...)
```

Providers:

```text
OpenAIAdapter
GeminiAdapter
AnthropicAdapter
```

The AI orchestrator remains provider-neutral.

---

# 20. Layer 7 — Data

## PostgreSQL

Initial database strategy:

```text
platform.*
restaurant.*
healthcare.*
legal.*
salon.*
```

### Rule

A module owns its schema.

Cross-module direct SQL is forbidden.

Cross-module data needs an explicit application contract or event.

---

# 21. Repository Rules

Repositories belong to the module that owns the entity.

A repository must:

- enforce tenant scope;
- avoid leaking EF entities upward;
- provide resource ownership checks;
- support cancellation;
- avoid arbitrary cross-module queries.

A legitimate cross-tenant operation must be explicit.

---

# 22. Tenant Query Filter

The default behavior is:

```text
Tenant context exists -> only current tenant
Tenant context missing -> zero tenant-owned rows
```

Never:

```text
Tenant context missing -> all rows
```

Global filters are defense in depth, not the sole security boundary.

---

# 23. Layer 8 — Infrastructure

Infrastructure supplies technical implementations:

- database provider;
- Redis;
- background jobs;
- object storage;
- logging;
- tracing;
- secrets;
- HTTP clients;
- deployment.

Infrastructure must not contain industry policy.

---

# 24. Communication Rules

## Within modular monolith

Use:

- interfaces;
- application services;
- commands/queries;
- domain events.

Do not use internal HTTP calls merely to imitate microservices.

## Across independently deployed services

Use:

- HTTP/gRPC where appropriate;
- asynchronous events where appropriate.

## External providers

Use:

- provider APIs;
- webhooks.

---

# 25. Contract Stability

Contracts are architecture boundaries.

Changing a contract requires checking:

- all consumers;
- integration adapters;
- AI tools;
- tests;
- tenant behavior.

Avoid exposing database-specific types.

---

# 26. API Contract Principles

Public API:

- versioned;
- authenticated where required;
- tenant-aware;
- idempotent where appropriate;
- documented;
- rate limited.

Error responses must not leak:

- another tenant's existence;
- database structure;
- provider credentials;
- internal stack traces.

---

# 27. AI Tool Security

Every AI tool invocation must pass:

```text
Authenticated subject
+
Tenant context
+
Authorization
+
Tool validation
+
Business rules
```

AI-generated identifiers are untrusted input.

---

# 28. Data Leakage Prevention

There are three boundaries to protect:

### Tenant boundary

Tenant A != Tenant B.

### Industry boundary

Restaurant != Healthcare != Legal != Salon.

### Provider boundary

Tenant A's Stripe credentials != Tenant B's Stripe credentials.

Every lookup must be scoped to the correct boundary.

---

# 29. Cross-Industry Promotion Rule

If two modules appear to need the same concept:

1. implement independently first;
2. observe real reuse;
3. determine whether semantics are actually identical;
4. only then promote a contract to Platform Core.

This avoids premature generic abstractions.

---

# 30. Module Registration

Industry modules self-register their:

- services;
- repositories;
- workflows;
- AI tools;
- configuration;
- routes where applicable.

Platform startup composes modules.

A new module should not require a rewrite of existing modules.

---

# 31. Module Enablement

Tenant configuration determines enabled modules.

A tenant should not be able to invoke a module it has not been assigned.

Module access must be checked server-side.

---

# 32. Observability

Every significant request should carry:

```text
CorrelationId
TenantId
ActorId/service identity
Module
Operation
Outcome
Latency
```

Do not put sensitive payloads into ordinary logs.

---

# 33. Resilience

External integrations require:

- timeout;
- bounded retries;
- exponential backoff;
- circuit breaking where useful;
- provider rate-limit handling;
- idempotency;
- health state.

One tenant's failing provider must not stall unrelated tenants.

---

# 34. Caching

Do not cache preemptively.

Use caching only when a measured hot path requires it.

Tenant-specific cache keys must contain tenant identity.

Integration caches must include provider/integration identity.

Never allow a shared cache key to return another tenant's data.

---

# 35. Background Jobs

Every job payload must carry sufficient context to restore:

- tenant;
- integration;
- correlation;
- actor/service identity where required.

Jobs must re-check authorization/business state when performing consequential actions.

---

# 36. File and Knowledge Storage

Tenant files must be isolated by tenant and, where relevant, module.

Recommended logical key:

```text
/{tenantId}/{module}/{resourceType}/{resourceId}/...
```

AI retrieval must filter by tenant and authorized knowledge scope before vector similarity ranking is used.

---

# 37. Knowledge / pgvector

Start with PostgreSQL + pgvector.

Metadata must include:

- tenant;
- module;
- document;
- authorization scope;
- embedding version.

Vector search without metadata filtering is unacceptable for multi-tenant data.

---

# 38. Workflow Data

Workflow state belongs to the module/domain that owns the business process.

Platform workflow infrastructure stores execution metadata, but must not become a dumping ground for industry entities.

---

# 39. Database Migration Rules

Migrations must:

- be backward-compatible where deployment overlap exists;
- preserve tenant isolation;
- avoid destructive changes without explicit migration plan;
- include indexes for tenant lookup;
- include foreign keys where appropriate;
- avoid cross-module foreign keys unless architecture explicitly requires them.

---

# 40. Performance Rules

Optimize for the actual scale.

Initial priorities:

1. correct tenant queries;
2. correct indexes;
3. bounded external calls;
4. efficient PostgreSQL queries;
5. background processing;
6. observability.

Do not optimize for hypothetical millions of tenants before real usage exists.

---

# 41. Compliance-sensitive Modules

Healthcare and Legal may require stronger isolation.

The architecture must support:

- dedicated database;
- dedicated encryption keys;
- stricter audit;
- restricted operators;
- regional storage;
- retention rules.

These are deployment/data-boundary options, not reasons to contaminate Platform Core with industry-specific rules.

---

# 42. Folder / Project Boundary

Target conceptual structure:

```text
Platform/
  Core/
  Identity/
  Tenancy/
  Authorization/
  Billing/
  Metering/
  AI/
  Workflows/
  Integrations/

Modules/
  Restaurant/
  Healthcare/
  Legal/
  Salon/

Infrastructure/
  Persistence/
  Cache/
  Jobs/
  Observability/
  Secrets/
```

The exact project split can remain a modular monolith.

---

# 43. Architecture Tests

Automated architecture tests should verify:

- Platform Core does not reference Industry Modules;
- Restaurant does not reference Healthcare;
- modules do not reference provider SDKs;
- controllers do not reference persistence;
- AI code does not reference EF;
- integration adapters do not reference unrelated industry business services.

---

# 44. Security Test Matrix

Minimum adversarial tests:

- wrong tenant JWT;
- wrong tenant resource ID;
- missing tenant context;
- forged tenant header;
- suspended tenant;
- tenant-bound bot key used against another tenant;
- shared gateway route resolving wrong tenant;
- cross-tenant cart/order IDOR;
- cross-tenant file access;
- cross-tenant vector search;
- webhook spoofing;
- payment callback replay;
- integration credential mix-up.

---

# 45. Architecture Acceptance Criteria

The architecture passes when:

- all eight boundaries are explicit;
- every module has an owner;
- every external provider has an adapter boundary;
- payment is separate from platform billing;
- tenant isolation is enforced by multiple layers;
- industry isolation is enforced by module and schema boundaries;
- AI has no direct data access;
- internal communication does not require fake HTTP;
- external communication is isolated;
- module addition is repeatable.

---

# 46. Implementation-Agent Rules

A coding agent must not:

- invent a new layer because a feature feels difficult;
- move business logic into Platform Core for convenience;
- create a generic abstraction without evidence;
- add a provider SDK to a module;
- bypass tenant filtering;
- use `IgnoreQueryFilters()` casually;
- copy external customer data without a defined ownership reason;
- turn a module into a service prematurely.

When uncertain, stop and explain the conflict.

---

# 47. Final Layer Contract

```text
CLIENT
  -> ENTRY
  -> PLATFORM CONTRACTS
  -> WORKFLOW
  -> INDUSTRY
  -> INTEGRATION CONTRACT
  -> DATA
  -> INFRASTRUCTURE

Cross-cutting:
Security
Observability
Audit
Configuration
```

The architecture is intentionally strict about ownership and intentionally pragmatic about deployment.
