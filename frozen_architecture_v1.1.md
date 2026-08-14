# Multi-Tenant AI SaaS Platform — Frozen Architecture v1.1

**Status**: APPROVED — ARCHITECTURAL BASELINE  
**Purpose**: Definitive shared mental model and architectural boundary for the platform.  
**Scope**: Production-grade multi-tenant, multi-industry AI SaaS platform.  
**Implementation rule**: Major structural changes are explicit architecture decisions, not accidental changes introduced during feature development.  
**Hard gate**: Phase 1 security isolation must be complete before Phase 2 refactoring begins.  

---

## 1. Product Vision

Build a multi-tenant, multi-industry AI SaaS platform where:
- Platform Core provides genuinely cross-industry capabilities.
- Individual industries are implemented as independent domain modules.
- External customer systems are accessed through an Integration Layer.
- AI operates as an orchestration and communication layer.
- The platform starts as a modular monolith.
- Individual components can later be extracted into services when scale, compliance, or organizational requirements justify it.

The platform supports two primary customer operating models:

### Native SaaS Customer
The customer uses the platform's own database and industry module.
```
Customer → Platform → Industry Module → Platform Database
```

### Integration Customer
The customer already has a system of record.
```
Customer → Platform → Industry Module → Integration Layer → Customer System
```
The customer's existing system remains the system of record unless the customer explicitly chooses migration or synchronization.

---

## 2. Fundamental Tenant Model
### 2.1 Tenant is the platform's isolation boundary

A Tenant represents one independently isolated business/customer instance on the platform.

There is intentionally no Tenant → Location hierarchy in the current architecture.

If a customer has ten locations, e.g.,
```
ABC Restaurant
 ├── Location 1
 ├── Location 2
 ├── Location 3
 ...
 └── Location 10
```
and all ten locations are onboarded independently, the platform represents them as:
- Tenant A
- Tenant B
- Tenant C
- ...
- Tenant J

Each tenant has its own:
- TenantId
- users/memberships
- credentials
- integrations
- configuration
- AI configuration
- channels
- business data
- authorization boundary
- billing/metering boundary
- audit boundary

We do not currently model:
- ParentTenant
- TenantLocation
- TenantGroup
- TenantBranch
- LocationMembership
unless a real future business requirement requires such a hierarchy.

**Architectural rule**: One platform Tenant = one independent security, configuration, integration, and billing boundary. This dramatically simplifies tenant isolation and avoids prematurely designing a hierarchy that the product does not currently need.

---

## 3. Core Architectural Principle

Shared platform capabilities belong in Platform Core. Industry-specific business capabilities belong in Industry Modules. External-system connectivity belongs in the Integration Layer.

The architecture must not become:
```text
if tenant == Restaurant
if tenant == Healthcare
if tenant == Legal
if tenant == Salon
if tenant == Customer123
if tenant == Customer456
```

Instead:
```
Platform Core
      |
      +---- Restaurant Module
      |
      +---- Healthcare Module
      |
      +---- Legal Module
      |
      +---- Salon Module
```

Tenant-specific behavior should primarily be driven by:
- configuration
- feature flags
- business rules
- workflows
- custom fields
- integrations
- permissions

Tenant-specific code should be exceptional, not normal.

---

## 4. Eight Logical Architectural Layers

```
          CLIENT LAYER
               |
               v
       API / ENTRY LAYER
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
       INTEGRATION LAYER
               |
               v
          DATA LAYER
               |
               v
         INFRASTRUCTURE
```

These are logical boundaries, not necessarily eight applications or eight microservices. The initial deployment remains a modular monolith.

---

## 5. Layer 1 — Client Layer

Potential clients:
- Web application
- Mobile application
- Admin portal
- AI voice interface
- Website chat
- SMS
- WhatsApp
- Tenant website
- Tenant mobile application
- External API clients
- Partner applications

The Client Layer:
- displays UI
- collects user input
- communicates through APIs
- manages client-side presentation state

The Client Layer does not contain authoritative business rules.

---

## 6. Layer 2 — API / Entry Layer

The API / Entry Layer is the controlled entry point into the platform.

Responsibilities:
- authentication
- tenant resolution
- authorization
- request validation
- API versioning
- rate limiting
- correlation IDs
- request tracing
- basic request logging
- routing
- security headers
- webhook entry
- channel authentication

Every request must establish a trustworthy security context before business logic executes.
```
Request → Authenticate → Resolve Tenant → Validate Tenant Status → Authorize → Execute Business Operation
```
The API must never trust a tenant ID supplied directly by the client. For example:
```
X-Tenant-Id: tenant-b
```
must never automatically establish:
```
CurrentTenant = tenant-b
```
Tenant context must originate from a trusted authentication/session/channel context and be validated server-side.

---

## 7. Tenant Resolution

Tenant resolution depends on the channel.

Examples:
- **Authenticated user**: JWT → User → TenantMembership → Authorized Tenant
- **Tenant API**: API credential → Credential owner → Tenant
- **Website chat**: Channel credential/widget identity → TenantChannel → Tenant
- **Voice/SMS/WhatsApp**: Inbound channel identifier → TenantChannel mapping → Tenant

**The important principle**: The caller supplies a credential or identity. The server determines which tenant that identity is allowed to represent.

---

## 8. Tenant Security Context

Tenant context must be explicit and available throughout the request/application pipeline.

```
Request → Authenticated Principal → Tenant Resolution → Tenant Security Context → Authorization → Application Service
```

The tenant context must not be obtained by arbitrary services from:
- request headers
- route parameters
- query parameters
- user-submitted DTOs
without independent authorization validation.

---

## 9. Layer 3 — Platform Core

Platform Core contains only capabilities that genuinely apply across industries.

Platform Core includes:
- **Tenancy**: Tenant, Tenant status, IndustryId, tenant configuration, tenant feature flags, tenant credentials, tenant channels, tenant integration configuration.
- **Identity**: Use the existing ASP.NET Core Identity / EF Core Identity foundation. Identity owns: users, passwords, authentication, roles, claims, sessions/tokens.
- **Membership**: User ↔ TenantMembership ↔ Tenant. A user can belong to multiple independent tenants. Authorization must always evaluate the relevant tenant membership.
- **Authorization**: Supports Platform Administrators, Tenant Administrators, Managers, Employees/users, Custom roles, permissions. Authorization is always tenant-aware.
- **Metering**: Tracks platform usage (AI calls, AI minutes, API calls, messages, workflow executions, storage, other billable metrics).
- **Billing**: Calculates what the tenant owes the platform. Billing is independent from business module logic, customer payment processing, and payment providers.
- **AI Orchestration**: AI orchestration contracts and infrastructure. AI never directly accesses the database.
- **Notifications**: Cross-industry notification infrastructure.
- **Audit**: Cross-industry audit infrastructure.
- **Workflow / Rules**: Cross-industry workflow infrastructure.
- **Payment abstraction**: IPaymentService is a Platform Core abstraction. Payment provider implementations belong in the Integration Layer.

---

## 10. Platform Core Must NOT Contain

Platform Core must not contain:
- Restaurant, Menu, Cart, Order, Patient, Medical diagnosis, Legal case, Salon service, Vehicle, RestaurantCustomer, HealthcarePatient, LegalClient, AutoCustomer
- Location-specific industry concepts
- Industry-specific workflows
- Industry-specific business rules
- Industry-specific settings
- OpenAI SDK implementation, Gemini SDK implementation, Anthropic SDK implementation, Stripe SDK implementation, Clover SDK implementation, Square SDK implementation

Platform Core defines abstractions where appropriate. Infrastructure/Integration implementations remain outside the domain boundary.

---

## 11. Industry Modules

Each industry module owns its domain completely.

- **Restaurant**: RestaurantCustomer, Menu, Category, Product, Modifier, Cart, Order, Kitchen, Pickup, Delivery, Reservation, RestaurantTenantSettings, Restaurant workflows, Restaurant AI capability contracts.
- **Healthcare**: Clinic, Provider, Patient, Appointment, Encounter, Service, Scheduling, Healthcare settings, Healthcare workflows.
- **Legal**: LawFirm, Lawyer, Client, Case, CaseNumber, Document, Task, Consultation, Legal settings, Legal workflows.
- **Salon**: Salon, Staff, Customer, Service, Appointment, Schedule, Package, Salon settings.

Modules do not share domain entities.

---

## 12. Restaurant Is Industry Module #1

The existing RestaurantBot POC is the starting material. It is not discarded, and it is not rewritten unnecessarily. It becomes `Modules.Restaurant`.

The objective is to move existing functionality into the correct architectural boundaries. The Restaurant module becomes the reference implementation for all future modules.

---

## 13. Restaurant Module Boundary

```
Modules.Restaurant
│
├── Domain
├── Application
├── Infrastructure
└── API
```
Restaurant-specific concepts stay here. Restaurant-specific settings belong in `RestaurantTenantSettings`. They do not belong in `Tenant`, `Platform.Core`, or `Platform.Tenancy`.

---

## 14. Layer 4 — Workflow / Rules

The Workflow / Rules Layer exists to prevent tenant-specific code forks.

Example:
```
WHEN OrderCreated
IF Order.Total > $100
THEN ApplyDiscount AND SendNotification
```
Another tenant:
```
WHEN OrderCreated
IF Order.Total > $500
THEN RequireManagerApproval
```

Capabilities include:
- business rules
- workflow definitions
- approval flows
- conditional actions
- scheduled actions
- automation
- notifications
- tenant-specific workflows

Preferred customization hierarchy:
```
Configuration → Rules → Workflows → Plugins / Extensions → Custom Code (Last resort)
```

---

## 15. Configuration Architecture

Configuration must be separated into clear categories.

- **Platform Configuration**: Cross-platform behavior (Tenant status, Industry, Feature flags, Channel configuration, Integration selection, AI configuration, Notification preferences).
- **Module Configuration**: Strongly typed module-specific configuration. Example: `RestaurantTenantSettings` contains restaurant-specific settings.

Do not create a generic `TenantSettings { Key, Value }` table for everything. That becomes an untyped dumping ground and destroys domain boundaries.

**Rule**: Generic configuration belongs to Platform Core. Strongly typed industry configuration belongs to the Industry Module.

---

## 16. Tenant Customization

Tenant behavior should be configurable. Potential tenant-specific differences:
- enabled features
- business rules
- workflows
- AI behavior
- prompts
- notification preferences
- integrations
- permissions
- custom fields
- channel settings

The platform should not create:
```
ABC_Restaurant_Code
XYZ_Restaurant_Code
Customer123_WorkflowClass
```
unless absolutely unavoidable.

---

## 17. Native SaaS Data Mode

For tenants with no external system:
```
Customer → Platform → Industry Module → Native Data Provider → PostgreSQL
```
Example:
```
Restaurant → OrderService → NativeOrderProvider → restaurant.orders
```
Tenant isolation is enforced through multiple layers. Not just one mechanism.

---

## 18. Tenant Isolation — Production Security Model

We do not consider `TenantId` + `EF Core Global Query Filter` to be sufficient by itself. Global query filters are a convenience and defense layer, not the sole security boundary.

The production model uses defense in depth:
```
Authentication
      ↓
Tenant Resolution
      ↓
Tenant Membership
      ↓
Authorization
      ↓
Application-level tenant enforcement
      ↓
Repository/data-access enforcement
      ↓
EF Core query filters
      ↓
Database safeguards where appropriate
```

---

## 19. Tenant Isolation Rules

Every tenant-owned record must have a tenant ownership relationship. Conceptually, `TenantId` must be present wherever tenant ownership is meaningful.

Cross-tenant access must fail even if a malicious caller:
- changes a route ID
- changes a request body TenantId
- changes an object ID
- changes a query parameter
- modifies JWT claims
- injects X-Tenant-Id
- invokess a background job
- calls an AI tool
- invokes a webhook
- manipulates an integration callback

---

## 20. Fail-Open Query Filter Prevention

A dangerous pattern is `TenantContext = null` causing the query filter to become "return all records". That is unacceptable. The system must fail closed.

```
Tenant context missing → SECURITY FAILURE → Do not query tenant data
```
Never return all rows when tenant context is missing.

---

## 21. Tenant Write Isolation

Read isolation is not enough. A tenant must not be able to create or modify data belonging to another tenant.

For example, a request body with `{ "tenantId": "tenant-B" }` submitted by Tenant A must not allow Tenant A to create a Tenant B record. The server establishes ownership. Client-supplied ownership identifiers are never authoritative.

---

## 22. Resource Authorization

Even within the same tenant:
- Tenant A: User 1, User 2
User 1 must not automatically have access to every resource.

Authorization must evaluate:
```
User + Tenant Membership + Role + Permission + Resource ownership + Operation
```
Example: "Can this user update this order?" is different from "Does this user belong to the tenant?" Both must be evaluated.

---

## 23. IDOR Prevention

All externally addressable resources must be authorization checked. Examples:
- `GET /orders/{id}`
- `GET /customers/{id}`
- `GET /cart/{id}`
- `PUT /appointments/{id}`
- `DELETE /documents/{id}`

Knowing a valid ID must never grant access. The server must establish:
```
Resource → Tenant → Authorized principal
```
before returning or modifying it.

---

## 24. Background Jobs and Tenant Isolation

Background jobs are part of the tenant security boundary. A job must carry explicit tenant context where applicable.

```
Job { TenantId, ResourceId, Operation }
```
A background worker must not depend on `HttpContext` for tenant resolution. Workers must explicitly establish and validate tenant context before accessing tenant data.

---

## 25. AI Tool Tenant Isolation

AI requests inherit the already-authorized tenant context. AI must never be allowed to say "Use Tenant B" and access Tenant B.

```
Authenticated Channel → Tenant Resolution → Authorized Tenant Context → AI Orchestrator → Tool → Industry Module
```
Tools operate inside the established tenant security context. The LLM does not determine the tenant.

---

## 26. Webhook Tenant Isolation

Webhook requests are not treated as trusted merely because they originate from an external provider. Webhook processing requires:
- signature verification
- provider verification
- endpoint identification
- tenant/integration resolution
- replay protection where required
- idempotency
- authorization of the target integration
- audit logging

The system must not trust a `tenantId` inside an arbitrary webhook body without independently establishing the integration relationship.

---

## 27. Tenant Status Enforcement

Tenant lifecycle states may include: Active, Suspended, Disabled, Pending.

A suspended tenant must not continue using protected platform functionality simply because an old JWT remains valid. Tenant status must be evaluated at the appropriate authorization boundary.

---

## 28. JWT Tenant-Role Contamination

JWT claims must not allow one tenant's role to leak into another tenant. For example, a user who is Admin in Tenant A and Employee in Tenant B must never become Admin everywhere. Authorization must resolve role/membership within the current tenant context.

---

## 29. Layer 5 — Integration Layer

External systems are accessed through a dedicated Integration Layer.

```
Industry Module → Integration Abstraction → Adapter → External System
```

Examples:
- **Healthcare**: IPatientService → EpicAdapter → Epic
- **Healthcare (different tenant)**: IPatientService → AthenaAdapter → Athena

The Healthcare module does not know which adapter is being used.

---

## 30. Integration Customer Data Mode

The customer's existing system remains the system of record. We do not require migration.

```
AI Platform → Industry Module → Integration Layer → Customer System
```

---

## 31. Three Data Operating Modes

| Mode | Description |
|---|---|
| **Mode A — Platform-managed** | Platform owns operational data |
| **Mode B — Tenant-system-backed** | External system remains system of record |
| **Mode C — Hybrid** | Platform owns some operational state; external system owns master data |

- **Mode A**: `Customer → Platform → Industry Module → PostgreSQL`
- **Mode B**: `Customer → Platform → Industry Module → Integration → External System`
- **Mode C**: `Customer → Platform → Industry Module` (with writes splitting to Platform DB and External System)

Data minimization applies to all three.

---

## 32. External Data Minimization

Do not blindly copy external databases. Platform may store:
- ExternalRecordId
- TenantId
- IntegrationId
- synchronization status
- timestamps
- necessary metadata
- explicitly required cached information
- audit information

External master data remains external. The platform does not become a second accidental system of record.

---

## 33. Integration Lifecycle

Every integration should have an explicit lifecycle.
```
NotConfigured → Configured → ConnectionTesting → Connected → Active → Degraded → Disconnected → Revoked
```

An integration has:
- Tenant ownership
- Integration type
- Provider
- credentials/reference
- configuration
- status
- health state
- last successful communication
- error state
- timestamps
- audit history

Integration credentials are never treated as ordinary tenant configuration.

---

## 34. Integration Credentials

Credentials must be:
- encrypted at rest
- protected from normal application reads
- scoped to the tenant/integration
- rotated where supported
- revocable
- audited
- stored in appropriate secret infrastructure in production

The application should not expose raw external credentials to frontend clients, AI, ordinary tenant users, logs, or audit payloads.

---

## 35. Integration Adapter Rule

Adapters translate. They do not make business decisions.

**Wrong**: `EpicAdapter` decides whether appointment is medically appropriate.  
**Correct**: `Healthcare Module` decides business operation → `EpicAdapter` translates operation to Epic API.

---

## 36. Integration Failure Isolation

One tenant's external system must not destabilize the platform. Required patterns include:
- timeouts
- retries where safe
- exponential backoff
- circuit breakers
- rate limiting
- connection limits
- bounded concurrency
- error isolation
- background processing
- health monitoring

If Tenant A's EHR goes down, Tenant B, C, and D must continue normally.

---

## 37. Integration Synchronization

Synchronization is explicitly controlled. It does not mean copying the entire external database.

Possible patterns:
- **Request/response**: Platform → External API → Response
- **Push**: External System → Webhook → Platform
- **Pull**: Platform → External API → Changed Records
- **Hybrid**: Webhook + Periodic reconciliation

The chosen strategy depends on the actual external system.

---

## 38. Synchronization Requirements

Where synchronization exists, the architecture must account for:
- external IDs
- idempotency
- ordering
- retries
- duplicate events
- missed events
- reconciliation
- conflict handling
- eventual consistency
- last successful sync
- failure state
- auditability

The system must not assume external systems provide perfect exactly-once delivery.

---

## 39. Integration Idempotency

External operations must be designed around idempotency. For example, `CreateOrder` should not create duplicate orders because a timeout caused the platform to retry. The platform should use provider-supported idempotency keys or an equivalent mechanism.

---

## 40. Integration Health

Each integration should have observable health information:
- Connected status
- Last successful call timestamp
- Last failure timestamp
- Failure count
- Latency

---

## 41. AI Orchestration

AI is an orchestration layer.

**AI does**: intent recognition, entity extraction, conversation context, capability selection, tool selection, natural-language response, conversation translation.  
**AI does not**: access database directly, determine authoritative pricing, determine inventory, calculate tax, authorize payments, override business rules, bypass permissions, determine tenant identity.

---

## 42. AI Tool/API Contract

AI communicates with industry modules through stable contracts.

**Wrong**: `AI → RestaurantService.GetMenu()`  
**Correct**: `AI → Tool/API Contract → Restaurant Application API → Business Service → Repository → Database`

The tool contract is stable and versioned. Internal implementation can change without breaking AI.

---

## 43. AI Security Context

Every AI action executes inside the caller's authorization context.
```
Customer → Channel → Tenant Resolution → Authorization → AI → Tool → Industry Module
```
AI does not receive elevated privileges.

---

## 44. AI Orchestration Contracts

The architecture defines `IAIOrchestrator`, `IToolRegistry`, and `IConversationContext` interfaces, but their implementations are deferred. The architecture does not yet commit to OpenAI, Gemini, Anthropic, Semantic Kernel, LangChain, or a specific memory/agent design.

---

## 45. AI Provider Adapters

AI providers belong behind an infrastructure/integration boundary. The Restaurant module does not know which provider is active.

---

## 46. AI Knowledge Layer

The platform will eventually support tenant-specific knowledge. Initial architecture: PostgreSQL + `pgvector`. A dedicated vector database is not introduced unless scale/functionality justifies it.

---

## 47. Payment Architecture

Payment processing is explicitly separate from Platform Billing.

- **Platform Billing**: Tenant → Usage → Metering → Billing → Tenant owes Platform. (e.g. Restaurant X owes platform $299/month).
- **Customer Payment Processing**: Customer → Restaurant → Payment Provider. (e.g. Restaurant customer's order = $42.50).

These systems must never be coupled.

---

## 48. Payment Abstraction

Industry modules use `IPaymentService`. Platform Core owns the abstraction; Integration Layer owns implementations.
```
Industry Module → IPaymentService → Tenant Payment Configuration → Selected Adapter → Payment Provider (Stripe, Clover, Square)
```
The industry module does not know which provider is being used.

---

## 49. Payment Lifecycle

Payment operations must be modeled as a lifecycle:
```
Created → Pending → Authorized → Captured → Succeeded
```
Actual provider states are translated into the platform's stable payment model.

---

## 50. Payment Idempotency

Payment operations must be idempotent. Especially: create payment, capture payment, refund payment, and webhook processing. A network timeout must not cause duplicate charges. Conceptually, `TenantId` + `Operation` + `IdempotencyKey` must uniquely identify a payment operation.

---

## 51. Payment Webhooks

The platform must support asynchronous provider webhooks:
```
Payment Request → Provider → Webhook → Signature Verification → Idempotency Check → Payment State Update → Domain Event
```
Webhook processing must not blindly trust the event body. Signature verification and transition validation are required.

---

## 52. Payment State Authority

The platform must distinguish between internal requested state and provider-confirmed state. A client cannot simply tell the platform `paymentStatus = succeeded`. The authoritative state must come from a trusted payment flow/provider confirmation.

---

## 53. Payment Data Storage

Platform may store: TenantId, Provider, TransactionId, Amount, Currency, Status, ProviderReference, CorrelationId, timestamps.  
Platform must **not** store: card numbers, CVV, bank account numbers, raw payment credentials, or payment tokens.

---

## 54. Billing vs Metering

Metering records usage.
```
AI Call Used → Metering → Usage Record → Billing Engine → Invoice
```
Usage records contain: TenantId, Service, MetricType, Quantity, Timestamp, CorrelationId. The billing engine determines pricing. Business modules do not calculate SaaS subscription charges.

---

## 55. Metering Architecture

Business modules report usage events (e.g., `Restaurant Module → AI Call Used → Platform Metering`). The module does not know that an AI call costs $0.02. Pricing belongs to billing/pricing infrastructure, allowing pricing models to change without modifying industry modules.

---

## 56. Audit Architecture

Significant operations generate audit events. Audit records include Tenant, Actor, Action, Timestamp, CorrelationId, Resource, and Result. Sensitive information must not be copied into audit logs.

---

## 57. Correlation IDs

Requests, jobs, integrations, AI calls, payments, and events should be traceable.
```
CorrelationId → API Request → AI Action → Tool Call → Industry Service → External API → Webhook
```
This is critical for production debugging.

---

## 58. Event-Driven Architecture

The platform supports internal domain events.
```
OrderCreated → Notification, Metering, AI, Analytics, Integration Sync
```
Start with in-process events. Introduce a message broker only when scale/reliability requirements justify it.

---

## 59. Background Processing

Long-running work must not block API requests. Background jobs are used for AI processing, external sync, document processing, notifications, and billing generation.

---

## 60. Background Job Reliability

Production background processing must account for retries, duplicate execution, idempotency, dead-letter handling, tenant context, correlation IDs, and monitoring. A job executing twice must not corrupt tenant data.

---

## 61. Data Layer

Primary database: PostgreSQL. Used for Platform Core, Tenant data, Industry data, configuration, billing, metering, and metadata.

---

## 62. PostgreSQL Schema Boundaries

Initial architecture: `platform.*`, `restaurant.*`, `healthcare.*`, `legal.*`, `salon.*`.  
Modules access only their own schema through their own repositories. No cross-module direct database queries.

---

## 63. Module Data Ownership

Each module owns its data. If Module A needs information from Module B, it uses Module B's Application Contract, not a direct database query.

---

## 64. Future Database Isolation

Initial: One PostgreSQL database + schema boundaries.  
Later: Modules (e.g. Healthcare) or specific Enterprise Tenants can be split to dedicated databases without redesigning the application.

---

## 65. Healthcare and Legal Are Stricter

Healthcare may require HIPAA-grade controls, stronger authorization, detailed audit, encryption, retention controls, and separate storage.  
Legal may require attorney-client confidentiality, strict document authorization, and matter-level access controls.  
The Platform Core must not be polluted with healthcare/legal business concepts.

---

## 66. Security Is Defense in Depth

No single mechanism is considered sufficient. Security is:
```
Authentication + Tenant Resolution + Tenant Membership + Authorization + Resource Ownership + Application Enforcement + Repository Enforcement + EF Query Filters + DB Safeguards + Webhook Verification + Credential Security + Audit + Monitoring
```

---

## 67. Redis

Redis or equivalent may be introduced for caching, session state, rate limiting, and temporary state. It is not the source of truth for core business data.

---

## 68. File Storage

Object storage is used for documents, images, audio, and attachments. Access must remain tenant-aware. Sensitive files must not become publicly accessible via raw URLs.

---

## 69. Infrastructure Layer

Provides technical implementations (PostgreSQL, Redis, object storage, jobs, queues, logging, metrics, tracing, secrets, deployment). It does not contain industry business rules.

---

## 70. Secrets Management

Production secrets must not live in `appsettings.json` or source control. They should be managed through environment variables or a cloud secrets manager. Tenant external credentials require encryption at rest.

---

## 71. Channel Architecture

The platform is a multi-channel AI automation platform.
```
Voice/SMS/WhatsApp/Chat/Website/Mobile/API → CHANNEL LAYER → Tenant Resolution → Authentication → AI Orchestration → Industry Module
```
Channels are independent from industries.

---

## 72. Channel Credentials

Tenant-specific channel configuration must be isolated. The platform must never use one tenant's channel credentials for another tenant.

---

## 73. Per-Tenant Bot Credentials

The current global API key model is not acceptable for production. Replace `GLOBAL_BOT_API_KEY` with tenant-bound credentials. Resolution must establish:
```
Credential → Tenant → Channel
```
before execution.

---

## 74. Notifications

// TWIL / SendGrid integration
Industry modules consume notification abstractions. The module does not directly depend on Twilio or SendGrid SDKs.

---

## 75. Portal Structure

- **Platform Admin Portal (Mandatory)**: Owned by us. Used for tenant management, subscriptions, billing, credentials, monitoring, audit.
- **Merchant Portal (Optional)**: Used by merchants to configure business settings, channels, AI behavior, manage data, and view transactions.
- **Customer UI**: Not required to be built by the platform. Customers consume the platform via APIs, SDKs, or channels.

The platform is API-first.

---

## 76. Custom Fields

Allowed where they represent tenant-specific variation without corrupting the domain model. They must not replace proper domain modeling.

---

## 77. No Premature Universal Entities

Do not create `TenantEndCustomer`, `UniversalAppointment`, or `UniversalOrder` merely because multiple industries have similar words. Keep `RestaurantCustomer`, `HealthcarePatient`, and `LegalClient` independent until a cross-industry requirement proves a shared abstraction is necessary.

---

## 78. Payment, Billing, and Metering Separation

Three separate concepts:
- **Customer Payment**: Customer pays tenant.
- **Metering**: Measures tenant usage.
- **Platform Billing**: Charges tenant for platform usage.

These must remain architecturally separate.

---

## 79. Production Observability

The platform must eventually provide structured logs, metrics, distributed tracing, correlation IDs, integration health, and monitoring.

---

## 80. Rate Limiting

Rate limits must eventually account for tenant, user, credential, endpoint, channel, and integration boundaries. One abusive tenant must not consume all capacity.

---

## 81. External Provider Isolation

External integrations require bounded resources. Per-integration limits, timeouts, concurrency limits, and circuit breakers ensure one tenant's slow API does not consume all HTTP connections or worker threads.

---

## 82. API Versioning

Public APIs and stable AI tool contracts must be versioned (e.g. `v1`, `v2`).

---

## 83. API Contract Stability

The AI layer depends on stable capabilities (`GetMenu`, `AddToCart`, `CreateOrder`, `CreateAppointment`). Internal services can change; the contract remains stable.

---

## 84. Native vs External Unified Business Interface

Industry modules should not duplicate business flows.
```
AppointmentService → NativeAppointmentProvider / ExternalAppointmentAdapter
```
Tenant configuration determines which provider is active.

---

## 85. Restaurant Order Example

- **Native**: `AI → Restaurant Module → Order Service → Native Order Provider → PostgreSQL`
- **Integration**: `AI → Restaurant Module → Order Service → POS Adapter → Customer POS`

The AI experience remains the same.

---

## 86. Healthcare Appointment Example

- **Native**: `AI → Healthcare Module → Appointment Service → Native Provider → PostgreSQL`
- **External**: `AI → Healthcare Module → Appointment Service → EHR Adapter → Customer EHR`

---

## 87. Architecture Does Not Start With Microservices

- **Initial**: Modular Monolith + PostgreSQL + Background Jobs
- **Next**: Redis + Message Queue + Better Observability
- **Then (only if justified)**: Extract AI, Billing, Integration, or Notification Services.

Microservices are an optimization for scale, not an architectural status symbol.

---

## 88. Initial Code Organization

```
/src
  /Platform
    /Platform.Core
    /Platform.Identity
    /Platform.Tenancy
    /Platform.Authorization
    /Platform.Configuration
    /Platform.Features
    /Platform.Metering
    /Platform.Billing
    /Platform.AI
    /Platform.Workflows
    /Platform.Notifications
    /Platform.Audit
    /Platform.Payments

  /Modules
    /Restaurant
      /Restaurant.Domain
      /Restaurant.Application
      /Restaurant.Infrastructure
      /Restaurant.Api
    /Healthcare
    /Legal
    /Salon

  /Integrations
    /Payments
    /ExternalSystems
    /AI
    /Notifications

  /Infrastructure
    /Persistence
```

---

## 89. Architectural Dependency Rule

The dependency direction is critical.
```
Platform Core ← Industry Modules ← Integration Implementations
```
Concrete providers must not leak into domain logic.

---

## 90. Integration Adapters Must Remain Dumb Translators

Adapters map data formats. They do not make business decisions.

---

## 91. Eventual Consistency

External integrations may be eventually consistent. The architecture must model states like `Pending`, `Processing`, `Succeeded`, `Failed`, and `RequiresReconciliation`.

---

## 92. Reconciliation

Reconciliation processes must eventually identify and resolve discrepancies between platform and external states (e.g. payments, orders, appointments).

---

## 93. Data Ownership Rule

The authoritative source must be explicit. The system must not create competing sources of truth.

---

## 94. Platform-Level Audit vs Module-Level Audit

Platform owns the audit framework. Industry modules produce domain audit events that are processed by the platform framework.

---

## 95. Architecture Expansion Strategy

```
Restaurant → Healthcare → Legal → Salon
```
Each new module tests different assumptions. Do not generalize automatically.

---

## 96. Phase 1 — Security + Multi-Tenant Isolation Foundation

**Hard gate**: No new industry, AI implementation, payment provider, or refactoring begins until Phase 1 security tests pass.

Required security areas:
- Tenant isolation (filters, membership, routing, IDOR, JWT roles)
- Credentials (per-tenant keys, secrets encryption)
- Webhooks (verification, replay protection)
- Invitations (token security, expiration)
- Background jobs (context propagation)
- AI (context isolation)
- Integrations and payments (idempotency, validation)

---

## 97. Phase 1 Test Rule

The existing 108 integration tests remain passing unless a test explicitly validated insecure behavior. If security fixes invalidate a test, update and review the test expectation. The test suite must explicitly attack tenant boundaries.

---

## 98. Phase 2 — Extract Platform Core + Restaurant Module

Refactor Restaurant into `Modules.Restaurant` and extract shared code to `Platform.*`. Define interfaces only (no provider implementations yet) for:
- `IAIOrchestrator`
- `IToolRegistry`
- `IConversationContext`
- `IPaymentService`
- `INotificationService`

Success criterion: A new developer can understand how to add a new industry by examining the Restaurant module without finding restaurant-specific assumptions in Platform Core.

---

## 99. Phase 3 — Stabilize Platform Core

Complete core tenancy, identity, authorization, metering, billing foundations, workflow foundations, and integration/AI abstractions.

---

## 100. Phase 4 — Integration Framework + Production Hardening

Implement concrete payment (Stripe, Clover), notification, and external adapters. Set up secrets management, TTL cleanup jobs, observability, and deployment pipelines.

---

## 101. Phase 5 — Healthcare

Build Healthcare module (appointment booking, patient records). Apply stricter authorization and isolation. No changes to Restaurant.

---

## 102. Phase 6 — Legal

Build Legal module (clients, cases, task tracking).

---

## 103. Phase 7 — Salon

Build Salon module (appointments, schedules, packaging).

---

## 104. Production Failure Principles

The architecture assumes failures:
- External API failure → Isolate tenant
- Payment timeout → Do not duplicate charge
- Webhook duplication → Idempotently ignore
- Background job retry → Idempotent processing
- Missing tenant context → Fail closed
- Unknown resource → Do not leak existence across tenants
- Suspended tenant → Reject protected operations
- AI hallucination → Backend remains authoritative
- LLM outage → Platform business data remains safe
- Tenant overload → Other tenants remain unaffected

---

## 105. Non-Negotiable Architectural Rules

1. Do not create tenant-specific code forks by default.
2. Do not put industry logic into Platform Core.
3. Do not put external integrations directly into industry business logic.
4. Do not allow AI direct database access.
5. Do not copy external customer databases unnecessarily.
6. Do not start with unnecessary microservices.
7. Do not build integrations before validating customer demand.
8. Do not tightly couple billing to individual industry modules.
9. Do not allow one tenant's external API failure to affect other tenants.
10. Do not rewrite the Restaurant application unnecessarily.
11. Keep interfaces and boundaries stable.
12. Prefer configuration, rules, and workflows over custom code.
13. Keep the customer's existing system as source of truth in integration mode.
14. Restaurant is the first Industry Module, not the architecture definition.
15. Extract services only when scale, compliance, or organizational requirements justify it.
16. Global query filters are not the sole tenant-security mechanism.
17. Tenant context must fail closed.
18. Client-supplied TenantId is never authoritative.
19. Background jobs must preserve tenant isolation.
20. AI tools must execute within authorized tenant context.
21. Webhooks must be authenticated and idempotent.
22. Payment operations must be idempotent.
23. Payment state must not be trusted from clients.
24. Platform Billing and Customer Payment Processing remain separate.
25. External integrations must be isolated from one another.
26. External systems remain source of truth unless explicitly configured otherwise.
27. Modules cannot directly access another module's database.
28. Industry-specific customer entities must remain inside their modules.
29. Do not create universal domain abstractions without demonstrated cross-industry need.
30. Do not introduce a Tenant/Location hierarchy unless a real product requirement requires it.
31. One independent business/location onboarded independently is one Tenant.
32. Production secrets must never be committed to source control.
33. Sensitive industry modules must support stricter security and storage boundaries.
34. Architecture changes require explicit architectural decisions.

---

## 106. Final Target Architecture

```
                         CLIENTS
                            |
                            v
                  API / ENTRY LAYER
                            |
                            v
                  ┌──────────────────┐
                  │  PLATFORM CORE   │
                  │                  │
                  │ Identity         │
                  │ Tenancy          │
                  │ RBAC             │
                  │ Configuration    │
                  │ Feature Flags    │
                  │ AI Orchestration │
                  │ Metering         │
                  │ Billing          │
                  │ Notifications    │
                  │ Audit            │
                  └────────┬─────────┘
                           |
                           v
                 WORKFLOW / RULES
                           |
                           v
              ┌────────────────────────┐
              │    INDUSTRY MODULES    │
              │                        │
              │ Restaurant             │
              │ Healthcare             │
              │ Legal                  │
              │ Salon                  │
              └───────────┬────────────┘
                          |
                          v
                 INTEGRATION LAYER
                          |
              ┌───────────┴───────────┐
              |                       |
       Native Provider        External Adapters
              |                       |
              v                       v
         PostgreSQL             Customer Systems
                                EHR / POS / CRM /
                                Legal / ERP / etc.
                          |
                          v
                    DATA LAYER
                          |
              ┌───────────┼───────────┐
              |           |           |
          PostgreSQL     Redis      Storage
              |
           pgvector
                          |
                          v
                  INFRASTRUCTURE
                          |
              Logging / Metrics /
              Tracing / Jobs /
              Queues / Deployment
```

---

## 107. Golden Production Request Flow

```
Client
   ↓
API / Channel Entry
   ↓
Authentication
   ↓
Tenant Resolution
   ↓
Tenant Status Validation
   ↓
Membership Validation
   ↓
Authorization
   ↓
AI / Workflow / Domain Service
   ↓
Industry Module
   ↓
Provider Abstraction
   │
   ├──────────────→ Native Provider → PostgreSQL
   │
   └──────────────→ External Provider → Adapter → External System
```

For AI:
```
Customer → Channel → Tenant Resolution → Authorization → AI Orchestrator → Stable Tool Contract → Industry Module → Business Service → Provider
```
The LLM never becomes the authority.

---

## 108. Golden Security Model

```
             ┌────────────────────┐
             │ Authentication     │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ Tenant Resolution  │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ Membership         │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ Authorization      │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ Resource Ownership │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ Application Rules  │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ Repository Rules   │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ EF Query Filters   │
             └─────────┬──────────┘
                       ↓
             ┌────────────────────┐
             │ DB Safeguards      │
             └────────────────────┘
```
Every layer assumes the layer below it can fail.

---

## 109. Architecture Decision Summary

The platform is a multi-tenant, multi-industry, modular SaaS platform with AI orchestration, native data support, external-system integration, multi-channel access, and production-grade tenant isolation.

We separate:
- Customer Payments ≠ Metering ≠ Platform Billing.

We treat tenant isolation, authorization, idempotency, webhook security, integration isolation, AI tool security, and background job security as first-class concerns.

---

## 110. Final Architectural Position

- **Tenant model**: One independent business/location = one Tenant. No location hierarchy.
- **Domain model**: Industry owns its domain. No speculative universal entities.
- **AI**: AI orchestrates. Backend decides. No direct database access.
- **Integration**: Customer system remains source of truth in integration mode. No blind replication.
- **Security**: EF Core filters are one defense layer, not the security boundary.
- **Payments**: Customer payment processing is completely separate from SaaS billing.
- **Configuration**: Configuration → Rules → Workflows → Extensions → Custom Code.
- **Architecture**: Modular monolith first.
- **Database**: PostgreSQL with schema boundaries initially.
- **Scaling**: Extract only when actual scale/compliance/organizational requirements justify it.
- **Industry expansion**: Restaurant → Healthcare → Legal → Salon.

**Most important product rule**: Restaurant is our first module, not our architecture.  
**Most important engineering rule**: A tenant boundary must remain trustworthy regardless of whether the request comes from a browser, mobile app, API, AI tool, background worker, webhook, integration, or internal service.
