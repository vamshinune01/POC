# Multi-Tenant AI SaaS — Phase-by-Phase Implementation Specification v2.0

**Purpose:** Execution contract for the coding agent.  
**Rule:** Work phase by phase. Do not jump ahead. Each phase has prerequisites, allowed scope, deliverables, tests, acceptance criteria, and exit criteria.

---

# 1. Execution Rules

## 1.1 Source of truth

The agent must follow:

1. Frozen Architecture;
2. Detailed Architecture Specification;
3. This Implementation Specification;
4. Existing code and tests.

If these conflict, do not silently choose. Report the conflict.

## 1.2 No opportunistic refactoring

Do not combine:

- security fixes;
- module extraction;
- payment integration;
- AI redesign;
- database redesign

into one uncontrolled change.

Each phase has a purpose.

## 1.3 Preserve working behavior

The Restaurant POC is the reference implementation.

Do not rewrite it merely to make the code look cleaner.

---

# 2. Phase Map

```text
Phase 1  Security + Multi-Tenant Foundation
Phase 2  Extract Platform Core + Restaurant Module
Phase 3  Stabilize Platform Core
Phase 4  Integration Framework + Production Hardening
Phase 5  Healthcare
Phase 6  Legal
Phase 7  Salon
```

Hard gate:

> Phase 1 must be proven before Phase 2 begins.

---

# 3. Phase 1 — Security + Multi-Tenant Isolation

## Goal

Make tenant isolation real and fail closed before structural refactoring.

### Workstream 1 — Secret hygiene

Move secrets from:

- source control;
- plaintext configuration;
- unsafe deployment configuration

to managed secret storage.

Required:

- database credential;
- JWT signing secret;
- bot credentials.

Rotate exposed values.

### Acceptance

- no production secret in source;
- deployment retrieves secrets securely;
- old exposed credentials invalidated.

---

## Workstream 2 — Fail-closed query filter

Current anti-pattern:

```text
CurrentTenantId == null OR TenantId == CurrentTenantId
```

Required:

```text
CurrentTenantId exists -> scope to tenant
CurrentTenantId missing -> no tenant rows
```

Legitimate cross-tenant operations must be explicit and auditable.

### Tests

- no tenant context;
- wrong tenant;
- correct tenant;
- admin cross-tenant operation.

---

## Workstream 3 — Per-tenant bot credentials

Create conceptually:

```text
TenantBotCredential
  Id
  TenantId
  KeyHash
  Label
  Status
  CreatedAt
  RotatedAt
  RevokedAt
```

Credential resolution establishes tenant context when the credential is tenant-bound.

Shared-gateway credentials are allowed only where the architecture explicitly requires tenant discovery from a verified routing input.

### Security

- hash keys;
- never store plaintext API keys;
- constant-time verification where applicable;
- rotation;
- revocation;
- audit.

---

## Workstream 4 — Tenant status

A tenant with status:

```text
Active
Suspended
Disabled
```

must not access protected operations when inactive.

Status is checked server-side.

No cache initially.

---

## Workstream 5 — Ownership assertions

For resource-by-ID operations:

```text
resource.TenantId == currentTenant
```

must be enforced.

Do not rely only on global query filters.

---

## Workstream 6 — Adversarial tests

Required:

- cross-tenant cart access;
- cross-tenant order access;
- cross-tenant customer access;
- tenant header spoofing;
- JWT tenant contamination;
- suspended tenant;
- wrong bot credential;
- credential revocation;
- webhook verification;
- invitation security;
- IDOR attempts.

---

## Workstream 7 — Baseline tests

Run the entire existing suite.

Do not assume an old test count is still correct.

If a test expected insecure behavior, update the test and document why.

### Phase 1 Exit

Phase 1 passes only when:

- security tests pass;
- tenant isolation is demonstrated;
- secret hygiene is complete;
- tenant status enforcement is complete;
- full baseline suite passes;
- failures are reviewed rather than ignored.

---

# 4. Phase 2 — Extract Platform Core + Restaurant Module

## Goal

Turn the existing Restaurant POC into the first clean industry module.

### Layer focus

```text
Layer 2 API/Entry
Layer 3 Platform Core
Layer 4 Workflow
Layer 5 Restaurant
Layer 7 Data
```

Do not implement production external adapters yet unless required to preserve current behavior.

---

## Step 2.1 — Create boundaries

Target:

```text
Platform/
Modules/
Integrations/
```

Keep the modular monolith.

---

## Step 2.2 — Move platform concepts

Platform concepts:

- Tenant;
- User;
- Membership;
- Roles;
- Permissions;
- Feature flags;
- platform configuration.

Restaurant concepts:

- Menu;
- Product;
- Category;
- Cart;
- Order;
- Reservation;
- RestaurantCustomer.

Do not move concepts merely because they are used by multiple files.

---

## Step 2.3 — Restaurant settings

Move restaurant-specific tenant fields into:

```text
RestaurantTenantSettings
```

Do not leave restaurant columns inside generic Tenant just for convenience.

---

## Step 2.4 — Industry identification

Add:

```text
Tenant.IndustryId
```

Use a controlled string/registry identifier.

Do not use a C# enum that requires redeployment for every new industry.

---

## Step 2.5 — Module registration

Restaurant module registers:

- services;
- repositories;
- workflows;
- AI tools;
- configuration;
- routes if needed.

---

## Step 2.6 — Contracts

Define interfaces:

```text
IAIOrchestrator
IToolRegistry
IConversationContext
IPaymentService
INotificationService
```

Do not build unnecessary provider implementations in this phase.

---

## Step 2.7 — Schema boundaries

Target:

```text
platform.*
restaurant.*
```

Restaurant repositories access restaurant schema.

Platform repositories access platform schema.

Cross-schema business queries are replaced by contracts.

---

## Phase 2 Acceptance

A developer can add Healthcare without editing Restaurant business logic.

The Restaurant module is independently understandable.

---

# 5. Phase 3 — Stabilize Platform Core

## Goal

Finish reusable platform capabilities.

### Platform capabilities

- tenancy;
- identity;
- authorization;
- configuration;
- feature flags;
- metering;
- billing;
- AI orchestration contracts;
- workflow engine;
- audit;
- integration registry.

---

## 5.1 Metering

Define stable usage event contracts.

Example:

```text
AI_CALL
AI_MINUTE
API_REQUEST
MESSAGE
WORKFLOW_EXECUTION
STORAGE_GB
```

Every usage event must contain tenant and correlation information.

---

## 5.2 Billing

Define:

- pricing plans;
- billing periods;
- invoice;
- invoice line;
- adjustments;
- status.

Billing consumes metering.

Business modules do not calculate platform charges.

---

## 5.3 Workflow engine

Build generic execution infrastructure:

- triggers;
- conditions;
- actions;
- schedules;
- retries;
- versioning;
- audit.

Industry modules define business workflows.

---

## 5.4 AI orchestration

Implement provider-neutral orchestration.

AI tools are registered by modules.

AI cannot access repositories directly.

---

## 5.5 Audit

Standardize audit event format.

All important platform/module operations use the common audit mechanism.

---

## Phase 3 Acceptance

A new industry can use Platform Core without copying core infrastructure.

---

# 6. Phase 4 — Integration Framework + Production Hardening

## Goal

Connect the platform to real external systems safely.

### Layer focus

```text
Layer 6 Integration
Layer 8 Infrastructure
```

---

## 6.1 Generic integration registry

A tenant can configure:

```text
Integration
  TenantId
  Type
  Provider
  Status
  CredentialReference
  Settings
```

Credentials are referenced, not exposed.

---

## 6.2 Payment adapters

Implement:

```text
StripePaymentAdapter
CloverPaymentAdapter
```

Add others only from customer demand.

### Payment flow

```text
Industry
 -> IPaymentService
 -> Tenant Payment Configuration
 -> Adapter
 -> Provider
```

Never:

```text
Restaurant -> Stripe SDK
```

---

## 6.3 Payment webhook security

Require:

- signature verification;
- idempotency;
- transaction correlation;
- tenant/integration validation;
- audit.

Replay must not create duplicate business effects.

---

## 6.4 Notification adapters

Implement only providers with real use:

```text
Twilio
SendGrid
```

Keep provider SDKs in Integration.

---

## 6.5 External business-system adapters

Create abstractions only for real requirements.

Examples:

```text
IAppointmentProvider
IOrderProvider
ICustomerProvider
```

Adapters translate external APIs.

---

## 6.6 Integration resilience

Every external provider needs:

- timeout;
- bounded retry;
- backoff;
- circuit breaker where appropriate;
- rate-limit handling;
- health state;
- observability.

Tenant A's provider outage must not block Tenant B.

---

## 6.7 Production hardening

Complete:

- secret management;
- deployment pipeline;
- environment separation;
- logs;
- metrics;
- traces;
- health endpoints;
- background jobs;
- cleanup jobs;
- database backups/restore plan.

### Staging

Before paying customers, establish a non-production environment.

Do not continue routine development against the production database.

---

## Phase 4 Acceptance

At least one real payment adapter and one real notification adapter work through abstractions.

External provider failures are isolated and observable.

---

# 7. Phase 5 — Healthcare Module

## Goal

Prove the architecture works outside Restaurant.

### Module

```text
Modules.Healthcare
```

### Initial MVP

- clinics;
- providers;
- patients;
- appointments;
- schedules;
- patient communication.

### AI tools

```text
SearchProviderAvailability
GetAppointment
CreateAppointment
CancelAppointment
GetPatientCommunicationStatus
```

### Integration mode

Support:

```text
NativeHealthcareProvider
ExternalEhrAdapter
```

The AI and Healthcare business flow remain the same.

---

## Security

Healthcare must receive stricter:

- access control;
- audit;
- encryption;
- retention;
- data minimization.

Do not claim compliance merely because the architecture has security controls. Compliance is an explicit production workstream.

---

# 8. Phase 6 — Legal Module

## Goal

Prove confidentiality-heavy workflows.

### Module

```text
Modules.Legal
```

### Initial MVP

- firm;
- lawyers;
- clients;
- matters/cases;
- appointments;
- documents;
- tasks;
- intake.

### AI tools

```text
CreateClientIntake
GetMatterStatus
ScheduleConsultation
SearchAuthorizedMatterKnowledge
```

### Security

Strict client/matter authorization.

Attorney-client confidentiality must be enforced in:

- database access;
- files;
- AI retrieval;
- audit;
- integrations.

---

# 9. Phase 7 — Salon Module

## Goal

Validate scheduling and service workflows in a simpler vertical.

### Module

```text
Modules.Salon
```

### Initial MVP

- salon;
- staff;
- customers;
- services;
- schedules;
- appointments;
- packages.

### AI tools

```text
SearchServices
FindStaffAvailability
BookAppointment
RescheduleAppointment
CancelAppointment
```

---

# 10. Native vs External Data Contract

Every industry service must support a provider abstraction where external mode is required.

Example:

```text
IAppointmentProvider
    |
    +--> NativeAppointmentProvider
    |
    +--> ExternalEhrAppointmentAdapter
```

The module's business process remains constant.

---

# 11. Hybrid Data Rules

For hybrid tenants, document ownership explicitly:

```text
Customer master -> external
Session state -> platform
Payment transaction -> provider + platform metadata
AI conversation -> platform
Appointment master -> external
```

Do not let "hybrid" become an excuse for uncontrolled duplication.

---

# 12. AI Implementation Rules

Every AI tool:

1. validates arguments;
2. resolves tenant;
3. checks authorization;
4. calls application/domain service;
5. performs business rules;
6. performs side effect only after validation;
7. records audit;
8. emits usage event when billable;
9. returns a safe result.

AI output is never the final authority for business truth.

---

# 13. Workflow Implementation Rules

Workflow execution must be:

- tenant-scoped;
- versioned;
- auditable;
- retry-safe;
- idempotent where side effects occur.

A workflow may call:

- domain services;
- notifications;
- integrations;
- metering;
- audit.

It may not directly execute SQL against another module.

---

# 14. Testing Strategy

## Unit tests

For:

- domain rules;
- validators;
- pricing;
- workflow transitions;
- adapter mapping.

## Integration tests

For:

- database;
- tenant isolation;
- authentication;
- authorization;
- external adapters;
- payment webhooks.

## Architecture tests

For:

- forbidden dependencies;
- provider SDK leakage;
- cross-module imports;
- AI-to-database coupling.

## Adversarial tests

Treat security failures as release blockers.

---

# 15. Deployment Strategy

Initial:

```text
Source
 -> CI
 -> Build
 -> Test
 -> Container
 -> Managed Runtime
```

Environments:

```text
Development
Staging
Production
```

Production secrets come from managed secret storage.

---

# 16. Database Deployment Rules

Every migration must be reviewed for:

- tenant isolation;
- index coverage;
- rollback/recovery;
- data migration safety;
- schema ownership.

Never make a destructive migration solely to simplify code.

---

# 17. Observability Acceptance

For a production incident, the team must be able to answer:

- which tenant?
- which module?
- which operation?
- which integration?
- which correlation ID?
- what failed?
- how long?
- was a retry attempted?
- did a side effect occur?

---

# 18. Cost Discipline

Do not add infrastructure because it sounds enterprise.

Avoid until justified:

- Kubernetes;
- Kafka;
- Vault;
- dedicated vector DB;
- multi-region;
- per-tenant infrastructure;
- microservices.

Use managed services already available.

---

# 19. Definition of Done for Each Phase

A phase is done only when:

- implementation matches architecture;
- tests pass;
- security requirements pass;
- documentation reflects reality;
- no known cross-tenant vulnerability remains in scope;
- no forbidden dependency was introduced;
- migration/deployment impact is understood;
- the next phase's prerequisites are met.

---

# 20. Coding-Agent Output Contract

At the end of every task, the coding agent must report:

### Changed

Files/components changed.

### Why

Architecture reason.

### Tests

Exact commands and results.

### Security

Tenant/industry impact.

### Data

Schema/migration impact.

### Integrations

Provider/API impact.

### Deviations

Any deviation from architecture.

### Next

Only the next permitted task.

---

# 21. Phase Gate Checklist

## Phase 1 -> Phase 2

- [ ] Secrets secured
- [ ] Secrets rotated
- [ ] Tenant filter fail-closed
- [ ] Tenant context correct on all entry paths
- [ ] Per-tenant credentials
- [ ] Tenant status enforcement
- [ ] Ownership checks
- [ ] Adversarial tests
- [ ] Full test suite
- [ ] Production risk reviewed

## Phase 2 -> Phase 3

- [ ] Platform/Restaurant boundaries exist
- [ ] Restaurant-specific fields moved
- [ ] IndustryId implemented
- [ ] Restaurant module registered
- [ ] Schema boundaries enforced
- [ ] Platform interfaces defined
- [ ] Restaurant behavior preserved

## Phase 3 -> Phase 4

- [ ] Metering stable
- [ ] Billing stable
- [ ] Workflow engine stable
- [ ] AI contracts stable
- [ ] Audit stable
- [ ] Integration registry stable

## Phase 4 -> Phase 5

- [ ] Payment abstraction proven
- [ ] At least one payment adapter
- [ ] Webhook security
- [ ] Notification adapter
- [ ] External integration framework
- [ ] Staging environment
- [ ] Production observability

---

# 22. Explicit Non-Goals

The implementation agent must not introduce:

- microservices without a measured reason;
- direct database access from AI;
- direct provider SDKs inside modules;
- tenant-specific forks as the default customization mechanism;
- automatic full database synchronization;
- cross-industry database queries;
- giant generic domain models;
- premature caching;
- premature event brokers.

---

# 23. Final Implementation Principle

Build the smallest system that correctly enforces the architecture.

The order is deliberate:

```text
SECURITY
   ↓
BOUNDARIES
   ↓
PLATFORM CORE
   ↓
INTEGRATIONS
   ↓
NEW INDUSTRIES
   ↓
SCALE ONLY WHEN NEEDED
```

The platform should become more capable without becoming more tangled.

> **A new industry should be an addition, not a rewrite.**
> **A new provider should be an adapter, not a business-logic change.**
> **A new tenant should be configuration, not a code fork.**
> **A new AI channel should reuse the same business contracts.**
> **A security boundary should be enforced by design, not by convention.**
