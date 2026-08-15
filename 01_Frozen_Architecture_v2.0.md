# Multi-Tenant AI SaaS Platform — Frozen Architecture v2.0

**Status:** Proposed authoritative baseline for implementation  
**Purpose:** Long-term architecture contract for the platform and all future coding agents  
**Scope:** Multi-tenant, multi-industry AI SaaS; modular monolith first; explicit integration boundaries; strict tenant and industry isolation.

---

## 1. Executive Decision

The product is a **multi-tenant, multi-industry AI SaaS platform**. The existing Restaurant application is the first industry implementation, not the definition of the architecture.

The platform must support:

- tenants that use platform-managed data;
- tenants that already have a POS/CRM/EHR/ERP/legal system;
- hybrid tenants where some responsibilities remain external;
- multiple AI channels;
- tenant-specific workflows and configuration;
- multiple payment providers;
- future extraction of high-load components into services without redesigning business boundaries.

The default deployment is a **modular monolith**. Logical architectural boundaries are enforced through contracts and dependency rules even when implementations run in one process.

### Non-negotiable principle

> **Business logic is isolated by industry. Shared platform capabilities are isolated in Platform Core. External systems are isolated behind Integration adapters. Data ownership is explicit. AI never receives direct database access.**

---

## 2. Target Logical Architecture

The long-term architecture contains eight logical layers:

1. **Client / Channel Layer**
2. **API / Entry Layer**
3. **Platform Core**
4. **Workflow / Rules Layer**
5. **Industry Module Layer**
6. **Integration Layer**
7. **Data Layer**
8. **Infrastructure Layer**

These are architectural boundaries, not a mandate to create eight deployable applications.

```text
CLIENT / CHANNELS
       |
       v
API / ENTRY
       |
       v
PLATFORM CORE
       |
       v
WORKFLOW / RULES
       |
       v
INDUSTRY MODULES
       |
       v
INTEGRATION
       |
       v
DATA
       |
       v
INFRASTRUCTURE
```

### Important correction: communication is contract-based, not necessarily HTTP

A modular monolith must **not** simulate microservices internally by making HTTP calls between every layer.

Layer-to-layer communication is through:

- interfaces;
- application contracts;
- domain events;
- explicit commands/queries;
- DTOs/value objects where appropriate.

HTTP is used at actual external boundaries: client-to-API, webhook endpoints, and independently deployed services when they are eventually extracted.

This provides strong boundaries without unnecessary latency and operational complexity.

---

## 3. Layer Ownership and Dependency Direction

### Allowed dependency direction

```text
Client
  -> API/Entry
  -> Platform/Application contracts
  -> Workflow
  -> Industry module
  -> Integration abstraction
  -> Integration implementation
  -> Data/Infrastructure
```

The exact implementation may use dependency inversion, so the important rule is:

> A layer may depend on contracts owned by a lower-level or cross-cutting boundary, but it must not depend on another layer's concrete implementation.

### Forbidden patterns

- Restaurant code importing Healthcare entities.
- Healthcare code importing Legal repositories.
- Platform Core importing Restaurant services.
- Industry modules calling Stripe SDK directly.
- Industry modules querying another industry's tables.
- AI code constructing EF Core queries.
- Controllers containing business decisions.
- Integration adapters deciding industry business policy.
- Infrastructure deciding business rules.

---

## 4. Tenant Isolation

Tenant isolation is a security boundary, not a convenience.

### Required guarantees

Tenant A must never:

- read Tenant B's data;
- update Tenant B's data;
- delete Tenant B's data;
- infer Tenant B's existence through unauthorized APIs;
- use Tenant B's credentials;
- invoke Tenant B's integrations;
- access Tenant B's files;
- access Tenant B's AI knowledge;
- cause Tenant B's workflows to execute.

### Defense in depth

Tenant isolation uses multiple mechanisms:

1. authenticated tenant context;
2. authorization;
3. tenant-aware repositories;
4. EF Core global filters where appropriate;
5. explicit ownership checks for resource-by-ID operations;
6. secure integration credential resolution;
7. audit logging;
8. adversarial security tests.

No single mechanism is considered sufficient by itself.

### Tenant context rule

A missing tenant context must fail closed. It must never mean "all tenants."

Explicit cross-tenant operations are permitted only for tightly controlled Platform Admin/background operations and must use a visible, auditable escape hatch such as `IgnoreQueryFilters()`.

---

## 5. Industry Isolation

Industry isolation is distinct from tenant isolation.

A tenant belongs to an industry module. The platform must prevent accidental coupling such as:

```text
Restaurant -> Healthcare Patient
Healthcare -> Restaurant Order
Legal -> Salon Appointment
```

unless a future, explicitly designed cross-industry capability requires a shared abstraction.

### Rules

- Industry-specific entities remain in their module.
- Industry-specific repositories remain in their module.
- Industry-specific workflows remain in their module.
- Industry-specific database schemas remain separate.
- Industry modules cannot directly query another industry schema.
- Platform Core contains only genuinely cross-industry concepts.
- A concept is promoted to Platform Core only after evidence from multiple modules.

> **Never generalize from one industry merely because two concepts have similar names.**

---

## 6. Data Operating Modes

### Mode A — Platform-managed

```text
Customer -> Platform -> Industry Module -> Native Provider -> PostgreSQL
```

The platform is the system of record.

### Mode B — Tenant-system-backed

```text
Customer -> Platform -> Industry Module -> External Provider -> Tenant System
```

The customer's existing system remains the system of record.

### Mode C — Hybrid

```text
Customer -> Platform
              |
              +--> Platform-owned operational state
              |
              +--> External system master data
```

The ownership of each data category must be explicit.

### External data rule

Do not blindly copy external databases into the platform.

Store only what is necessary for:

- correlation;
- operational caching;
- synchronization;
- audit;
- contractual service delivery.

---

## 7. Platform Core

Platform Core contains only reusable cross-industry capabilities:

- tenancy;
- identity;
- authentication foundations;
- authorization;
- configuration;
- feature flags;
- metering;
- billing;
- AI orchestration contracts;
- notification abstractions;
- audit;
- integration registration;
- payment abstraction;
- common workflow execution infrastructure.

It must not contain:

- Restaurant entities;
- Healthcare entities;
- Legal cases;
- Salon services;
- industry-specific workflows;
- industry-specific pricing/business policy.

---

## 8. Identity and Authentication

Existing ASP.NET Core Identity / EF Core Identity remains the foundation.

Identity handles:

- users;
- passwords;
- authentication;
- roles;
- claims;
- sessions/tokens.

Identity does **not** define industry behavior.

Tenant authorization is a separate concern layered on top of identity.

---

## 9. Tenant Membership and Authorization

Authorization must answer both:

1. Who is the authenticated subject?
2. What is that subject allowed to do inside this tenant?

Roles may include:

- Platform Administrator;
- Tenant Administrator;
- Manager;
- Employee/User;
- custom tenant roles.

Every protected resource access must be evaluated in tenant context.

Client-supplied tenant identifiers are never authoritative.

---

## 10. Configuration and Feature Flags

Tenant customization follows:

```text
Configuration
    ↓
Rules
    ↓
Workflows
    ↓
Extensions
    ↓
Custom code (last resort)
```

Industry-specific strongly typed settings belong to the industry module, e.g.:

```text
restaurant.RestaurantTenantSettings
healthcare.HealthcareTenantSettings
```

Do not create a giant generic key/value settings table for concepts that have a stable domain model.

---

## 11. AI Architecture

AI is an orchestration client of the platform, not a privileged database user.

```text
AI
 |
 v
Tool/API Contract
 |
 v
Application / Domain Service
 |
 +--> Native Provider
 |
 +--> External Adapter
```

AI decides:

- intent;
- entities;
- conversational context;
- candidate tool.

Backend decides:

- authorization;
- existence;
- availability;
- pricing;
- business rules;
- persistence;
- external side effects.

### AI must never

- query PostgreSQL directly;
- construct arbitrary SQL;
- bypass authorization;
- select an arbitrary tenant;
- invoke an adapter without backend policy;
- invent transaction results.

---

## 12. AI Tool Contracts

Examples:

```text
GetCustomer
CreateAppointment
GetAppointment
CancelAppointment
GetOrder
CreateOrder
GetOrderStatus
SearchKnowledge
```

Tool contracts are stable application-facing contracts. They should not expose EF entities.

The same tool can resolve to different providers:

```text
GetAppointment
    |
    +--> NativeAppointmentProvider
    |
    +--> ExternalEhrAppointmentAdapter
```

---

## 13. Workflow and Rules Architecture

Platform Core supplies a generic execution framework.

Industry modules define industry-specific workflows.

Example:

```text
Restaurant:
OrderCreated -> Validate -> Payment -> Kitchen -> Notification

Healthcare:
AppointmentRequested -> Eligibility -> ProviderAvailability -> Booking -> Reminder

Legal:
NewClient -> ConflictCheck -> Intake -> MatterCreation -> Assignment
```

The engine is reusable; the states and business meaning belong to the module.

Tenant-specific variations are configuration/rules/workflows, not code forks.

---

## 14. Industry Modules

Initial modules:

1. Restaurant
2. Healthcare / Clinic
3. Legal
4. Salon / Beauty

Each module owns:

- entities;
- repositories;
- business services;
- validators;
- workflows;
- tool contracts;
- module-specific settings;
- module-specific schema.

Each module consumes Platform Core services rather than reimplementing them.

---

## 15. Restaurant as Reference Module

The current Restaurant POC is refactored, not rewritten.

Target:

```text
Modules.Restaurant
```

The module owns:

- menu;
- categories;
- products;
- modifiers;
- customers;
- cart;
- orders;
- kitchen;
- reservations;
- restaurant-specific settings;
- restaurant AI tools.

Platform Core owns only the capabilities used by Restaurant and other industries.

---

## 16. Integration Layer

Every external provider is isolated behind an adapter.

Examples:

```text
StripePaymentAdapter
CloverPaymentAdapter
SquarePaymentAdapter

EpicAdapter
AthenaAdapter
SalesforceAdapter
ShopifyAdapter
CustomRestApiAdapter
```

Industry code talks to an abstraction:

```text
IPaymentService
IAppointmentProvider
IOrderProvider
ICustomerProvider
```

The adapter translates the contract to the provider API.

Adapters must not decide industry business policy.

---

## 17. Payment Architecture

Payment processing is completely separate from platform SaaS billing.

### Platform billing

"What the tenant owes us."

### Customer payment processing

"What the tenant's customer pays the tenant."

The second is an Integration concern.

```text
Industry Module
    |
    v
IPaymentService
    |
    v
Tenant Payment Configuration
    |
    +--> Stripe Adapter
    +--> Clover Adapter
    +--> Square Adapter
```

The platform stores:

- tenant ID;
- provider;
- transaction ID;
- amount;
- currency;
- status;
- provider reference;
- correlation ID;
- timestamps.

The platform must never store raw card numbers or CVV.

---

## 18. Metering and Billing

Metering records usage.

Billing calculates charges.

```text
Module -> Usage Event -> Metering -> Usage Record -> Billing Engine -> Invoice
```

Examples:

- AI calls;
- AI minutes;
- messages;
- API requests;
- workflow executions;
- storage.

Business modules must not calculate the platform subscription bill themselves.

---

## 19. Notifications

Notification infrastructure is cross-industry.

Industry modules request:

```text
INotificationService
```

Adapters may implement:

```text
Twilio
SendGrid
Email/SMS providers
```

The industry module does not know provider-specific SDKs.

---

## 20. Audit

Important actions generate audit events:

- user creation;
- tenant changes;
- appointment creation;
- order creation;
- customer updates;
- external system access;
- integration connection;
- AI action;
- billing event;
- payment event.

Audit records include tenant, actor/service, action, resource, timestamp, correlation ID, and result metadata.

---

## 21. Event Architecture

Start with in-process domain events.

Example:

```text
OrderCreated
    |
    +--> Notification
    +--> Metering
    +--> Audit
    +--> Analytics
    +--> Integration Sync
```

Do not introduce Kafka/RabbitMQ merely because the architecture mentions events.

A message broker becomes justified when volume, durability, independent scaling, or organizational boundaries require it.

---

## 22. Background Jobs

Long-running or retryable operations use background processing:

- external synchronization;
- document processing;
- AI jobs;
- notifications;
- bulk imports;
- invoice generation;
- scheduled workflows.

HTTP requests should remain bounded and responsive.

---

## 23. Data Architecture

Primary database:

```text
PostgreSQL
```

Logical schemas:

```text
platform.*
restaurant.*
healthcare.*
legal.*
salon.*
```

Rules:

- modules write only their own schema;
- repositories are module-owned;
- cross-module direct SQL is forbidden;
- platform tables do not contain industry-specific columns merely for convenience.

Supporting storage:

- Redis for cache/session where justified;
- object storage for files/audio;
- pgvector for knowledge initially.

A separate vector database is not introduced until real scale/functionality justifies it.

---

## 24. Infrastructure

Initial infrastructure remains deliberately simple:

- GCP;
- Cloud Run or equivalent managed runtime;
- PostgreSQL/Supabase;
- Secret Manager;
- background job mechanism;
- object storage;
- logging/metrics/tracing.

No Kubernetes, Vault, Kafka, or multi-region deployment unless a real requirement justifies it.

---

## 25. Scalability

Start:

```text
Modular Monolith + PostgreSQL + Background Jobs
```

Then:

```text
+ Redis
+ Queue
+ Better Observability
```

Only extract services that have an actual reason to be independent:

- AI;
- billing;
- integrations;
- notifications.

The architecture must allow extraction without changing business contracts.

---

## 26. Security Requirements

Security is cross-cutting.

Required:

- tenant isolation;
- industry isolation;
- authentication;
- authorization;
- RBAC;
- secret management;
- encryption in transit/at rest;
- audit;
- rate limiting;
- input validation;
- webhook verification;
- least privilege;
- secure external credentials;
- resource ownership checks;
- adversarial testing.

Sensitive verticals require additional compliance before production.

---

## 27. Long-Term Architecture Rule

The system is not:

```text
Restaurant SaaS + a few extra features
```

It is:

```text
Platform Core
+
Industry Modules
+
Integration Layer
+
AI Orchestration
+
Multi-tenant Security
```

Restaurant proves the pattern. Healthcare, Legal, and Salon validate that the pattern is truly reusable.

---

## 28. Architecture Governance

A change is architectural if it changes:

- layer ownership;
- dependency direction;
- tenant isolation model;
- data ownership;
- integration contracts;
- deployment boundaries;
- identity/authorization model.

Architectural changes require an explicit decision record.

Feature development must not silently change architecture.

---

## 29. Definition of Done for Architecture

Architecture is considered structurally sound when:

- a new industry can be added without modifying unrelated modules;
- a tenant can switch integration providers without business logic changes;
- a payment provider can change without industry code changes;
- AI can use native and external data through the same business operation;
- tenant A cannot access tenant B;
- one industry cannot access another industry's data;
- external provider failure is isolated;
- Platform Core contains no industry business rules;
- the Restaurant module can be understood independently.

---

## 30. Final Position

This is the frozen target.

> **Use contracts to protect boundaries. Use in-process calls inside the modular monolith. Use HTTP only at real service/external boundaries. Keep tenant isolation and industry isolation as first-class security boundaries. Keep external systems behind adapters. Keep payment processing separate from SaaS billing. Keep AI behind controlled tool contracts.**

Any coding agent receiving this document must treat it as the architectural source of truth unless an explicit architecture decision supersedes it.
