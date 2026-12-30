# Frappe Integration Orchestrator — Analysis & Recommendation

**Purpose:** Determine whether a new agent is needed to orchestrate Frappe Specialist + Full-Stack Generator or if existing orchestrators can be extended.

**Date:** December 2026  
**Investigated:** Existing agent capabilities, Forge architecture, API contracts, and extensibility

---

## Executive Summary

**Recommendation:** Do NOT create a dedicated orchestrator agent yet. Instead, **extend `print-full-stack-generator`** to accept Frappe DocType specs and delegate to `frappe-specialist` for API generation.

This avoids duplication, keeps orchestration logic centralized, and aligns with Forge's existing multi-module pattern.

---

## 1. Existing Agents & Capabilities

### 1.1 Available Agents (from System Prompt)

| Agent | Purpose | Stateless | Delegation | Metadata Handoff |
|---|---|---|---|---|
| **frappe-specialist** | DocTypes, business logic, API generation | ❌ Maintains context | ✅ Can delegate to others | ✅ Returns typed schema + endpoints |
| **print-full-stack-generator** | Orchestrates BFF + UI + infra generation | ✅ Stateless | ✅ Delegates to BFF, UI, Infra agents | ✅ Accepts manifest, returns module contract |
| **print-bff-crud-generator** | .NET CRUD boilerplate for backend models | ✅ Stateless | ❌ Standalone | ✅ Input: model schema, output: C# DTOs + controllers |
| **print-ui-crud-generator** | Angular CRUD flows with form handling | ✅ Stateless | ❌ Standalone | ✅ Input: model schema, output: components + services |
| **print-module-connector** | Connect BFF module to UI with API integration | ✅ Stateless | ❌ Standalone | ✅ Input: BFF spec + UI spec, output: service layer + mocks |
| **print-bff-module-generator** | Backend module scaffold | ✅ Stateless | ❌ Standalone | ✅ Input: module name, output: folder structure |
| **print-ui-module-generator** | Frontend module scaffold | ✅ Stateless | ❌ Standalone | ✅ Input: module name, output: component structure |

### 1.2 Orchestrator Capability Assessment

**`print-full-stack-generator`** is the master orchestrator:
- Accepts a business requirement (domain, features, integrations)
- Delegates to `print-bff-module-generator`, `print-ui-module-generator`, `print-module-connector`
- Coordinates metadata handoff between agents
- Returns a fully integrated module (backend + frontend + glue code)

**Current Workflow:**
```
User Request
    ↓
print-full-stack-generator (orchestrator)
    ├─→ print-bff-module-generator (backend scaffold)
    ├─→ print-ui-module-generator (UI scaffold)
    └─→ print-module-connector (service layer + mocks)
    ↓
Integrated Module
```

---

## 2. Proposed Frappe + Full-Stack Workflow

### 2.1 Current Gap

When a user requests a Frappe-backed feature (e.g., "Build a CRM lead capture module"):

1. **frappe-specialist** generates:
   - Frappe DocType (Lead, Opportunity, Account, etc.)
   - Whitelisted APIs (`@frappe.whitelist` endpoints)
   - Validation logic
   - Multi-tenant data masking

2. **Full-Stack Generator** then needs to:
   - Understand the Frappe API contract (fields, endpoints, auth)
   - Generate Angular services that call those endpoints
   - Generate mocks matching the Frappe schema
   - Set up multi-tenant headers (X-Tenant-ID)
   - Handle Frappe's permission model (docstatus, assigned_to, etc.)

**Problem:** No bridge exists. Full-Stack Generator does not know how to:
- Parse Frappe DocType specs
- Extract API endpoints
- Generate Frappe-aware service layers
- Mock Frappe's multi-tenant isolation

### 2.2 Proposed Workflow (Option A: Extend Full-Stack)

```
User: "Build a CRM lead module with Frappe backend"
    ↓
print-full-stack-generator (enhanced)
    ├─→ frappe-specialist
    │   └─ Returns: DocType spec, API endpoints, auth model
    │
    ├─→ print-bff-module-generator (optional, for non-Frappe APIs)
    │
    ├─→ print-ui-module-generator
    │
    └─→ print-frappe-module-connector (NEW: Frappe-aware connector)
        ├─ Input: Frappe DocType spec + UI spec
        ├─ Output: Angular services bound to Frappe APIs
        ├─ Output: Mock Frappe documents
        └─ Output: Tenant header injection

Result: CRM module fully integrated with Frappe backend
```

**Pros:**
- Keeps orchestration centralized in one agent
- Reuses existing metadata handoff pattern
- Full-Stack still owns the "big picture"
- Minimal new agent (connector only)

**Cons:**
- Full-Stack needs to know Frappe domain logic (harder to maintain)

### 2.3 Proposed Workflow (Option B: Standalone Frappe Orchestrator)

```
User: "Build a CRM lead module with Frappe backend"
    ↓
print-frappe-integration-orchestrator (NEW)
    ├─→ frappe-specialist
    │   └─ Returns: DocType spec, API endpoints, tenant model
    │
    ├─→ print-full-stack-generator
    │   ├─→ print-ui-module-generator
    │   └─→ print-bff-module-generator (for derived REST layer, optional)
    │
    └─→ print-frappe-module-connector
        └─ Bridges Frappe + Full-Stack outputs

Result: CRM module with Frappe backend
```

**Pros:**
- Full-Stack stays domain-agnostic
- Frappe orchestration isolated
- Can specialize in Frappe domain concerns

**Cons:**
- Duplicates orchestration logic (Full-Stack + Frappe orchestrator both coordinate)
- More agents = higher failure surface
- Overkill if Frappe is just one integration option

---

## 3. API Contract & Metadata Handoff

### 3.1 Frappe Specialist Output (Proposed Schema)

```typescript
interface FrappeDocTypeSpec {
  doctype_name: string;
  module: string;
  fields: {
    name: string;
    fieldtype: string;
    required: boolean;
    options?: string;
    is_reference?: boolean;
    link?: string;  // For Link/Select fields
  }[];
  
  // REST API endpoints generated
  endpoints: {
    list: { method: 'GET'; path: string; auth: string };
    create: { method: 'POST'; path: string; auth: string };
    read: { method: 'GET'; path: string; auth: string };
    update: { method: 'PUT'; path: string; auth: string };
    delete: { method: 'DELETE'; path: string; auth: string };
  };
  
  // Multi-tenancy model
  multi_tenancy: {
    tenant_field: string;  // e.g., "company"
    isolation_level: 'row' | 'schema';
    tenant_header: string; // e.g., "X-Tenant-ID"
  };
  
  // Permissions
  permissions: {
    docstatus_field: string;
    assigned_to_field: string;
    owner_field: string;
  };
}
```

### 3.2 Module Connector Input (Frappe Variant)

```typescript
interface FrappeModuleConnectorInput {
  frappe_spec: FrappeDocTypeSpec;
  
  ui_module_spec: {
    component_names: string[];
    feature_routes: string[];
    module_path: string;
  };
  
  integration_config: {
    frappe_site_url: string;
    api_prefix: string;  // e.g., "/api/resource"
    auth_type: 'jwt' | 'api_key';
    tenant_isolation: 'header' | 'url_param';
  };
}
```

### 3.3 Module Connector Output (Frappe Variant)

```
generated/
├── services/
│   ├── lead.service.ts         (Frappe-bound service)
│   ├── lead.mock.ts            (Mock Frappe documents)
│   └── frappe-api.client.ts    (Tenant-aware HTTP client)
│
├── models/
│   └── lead.model.ts           (DTO matching Frappe schema)
│
└── interceptors/
    ├── tenant.interceptor.ts   (X-Tenant-ID header injection)
    └── frappe-error.interceptor.ts (Frappe error handling)
```

---

## 4. Authentication & Tenant Consistency

### 4.1 Frappe Authentication Model

| Scheme | Usage | Multi-Tenant Impact |
|---|---|---|
| **API Key** | Machine-to-machine, service accounts | Tenant isolation via row-level filters |
| **JWT (Session)** | Browser user sessions | Tenant resolved from user's default company |
| **Cognito (via Forge)** | Forge-integrated Frappe site | Tenant from Cognito `tenant_id` claim |

### 4.2 Forge Hard Rules (from AGENTS.md)

> "Every REST API requires `MultiTenancy` = true"
> "Tenant comes only from the access-token `tenant_id` claim"

### 4.3 Frappe + Forge Alignment

**Challenge:** Frappe's multi-tenancy is company-scoped; Forge's is claim-scoped.

**Solution:**
- Frappe Specialist generates a Cognito-aware endpoint that maps `tenant_id` claim → Frappe company
- Module Connector injects `X-Tenant-ID` header into all Frappe API calls
- Frappe site enforces row-level isolation on company field

**Result:** Frappe DocTypes are seamlessly multi-tenant when accessed through Forge's Cognito layer.

---

## 5. End-to-End Integration Validation

### 5.1 Validation Checkpoints

| Checkpoint | Who Validates | What It Checks |
|---|---|---|
| **DocType Schema** | frappe-specialist | Frappe syntax, field types, permissions |
| **API Spec Contract** | frappe-specialist | Endpoints match generated whitelisted methods |
| **Angular Service Binding** | print-frappe-module-connector | Service methods match API endpoints, correct HTTP verbs |
| **Mock Accuracy** | print-frappe-module-connector | Mock schema matches DocType spec |
| **Tenant Header Injection** | print-frappe-module-connector | All requests include X-Tenant-ID |
| **Multi-Tenant Query Filter** | frappe-specialist (backend) | Row-level filters applied at database query time |
| **Build & Test** | Full-Stack Generator (or user CI/CD) | Generated code compiles and mocks resolve |

### 5.2 Validation Gaps (If No Orchestrator)

If agents work independently:
- ❌ No one verifies that the Angular service calls the correct endpoint
- ❌ No one checks that mock schema matches Frappe fields
- ❌ No one ensures tenant header format is consistent
- ❌ No one traces the data flow end-to-end

**Solution:** Module connector or orchestrator must validate the full chain.

---

## 6. Extensibility for CRM, HRMS, ERPNext Modules

### 6.1 Current Design Patterns in Forge

**Genesis Modules** (opt-in backend capabilities):
- Caching, Messaging, FileStorage, Search, Notifications, Workflow, AI, Reporting, Sanitization
- Each has an interface + AWS implementation
- Swappable without domain code changes

**Canvas Modules** (opt-in UI capabilities):
- Forms, Tables, Dashboards, Export, Reports
- Composed into features

**Frappe Modules** (future opt-in):
- **Lead Management:** DocType + API + UI
- **Opportunity Management:** DocType + API + UI
- **Quote Generation:** DocType + API + UI + PDF export
- **Payroll:** DocType + API + UI + calculation engine
- **Attendance Tracking:** DocType + API + UI + rules engine

### 6.2 Extensibility Requirements

A Frappe orchestrator must support:

1. **Composability:** Multiple DocTypes in one module (Lead + Account + Contact)
2. **Relationships:** Link fields, child tables, many-to-many
3. **Workflows:** State machines (Lead → Opportunity → Quotation → Sales Order)
4. **Customizations:** Field validation, auto-computed fields, computed links
5. **Integrations:** Webhooks, background jobs (Print, PDF generation, notifications)

### 6.3 How This Guides Agent Design

**Option A (Extend Full-Stack):**
- Full-Stack must understand Frappe domain logic
- Hard to extend beyond basic CRUD
- Not ideal for complex ERPNext workflows

**Option B (Standalone Frappe Orchestrator):**
- Can specialize in ERPNext domain knowledge
- Easier to add Frappe-specific modules (Lead, Opportunity, Payroll, etc.)
- Reusable for non-Forge Frappe projects
- Better for long-term extensibility

---

## 7. Existing Agent Overlaps & Conflicts

### 7.1 Overlap Analysis

| Agent Pair | Overlap | Risk |
|---|---|---|
| **print-full-stack-generator** ↔ **frappe-specialist** | Both can generate APIs | If Full-Stack tries to generate REST layer for Frappe, duplication occurs |
| **print-module-connector** ↔ **print-frappe-module-connector** (hypothetical) | Both bridge backend + UI | If both exist, unclear which to call; must delegate clearly |
| **frappe-specialist** ↔ **print-frappe-integration-orchestrator** (hypothetical) | Both generate Frappe code | Should not overlap; specialist generates DocTypes, orchestrator coordinates |

### 7.2 Delegation Clarity

If a new agent is created, delegation must be explicit:

```
User: "Build a CRM module"
    ↓
Is this a Frappe-backed feature?
    YES → route to print-frappe-integration-orchestrator
    NO  → route to print-full-stack-generator
```

This requires either:
- **Steering rule** that detects Frappe keywords and routes appropriately
- **Explicit user choice** (e.g., "use Frappe backend")
- **Heuristic** in Full-Stack to detect Frappe requests and delegate

---

## 8. Lightweight Agent Names & Purposes

### Recommendation: Choose This Design

**Primary Choice: Extend Full-Stack (Option A)**

**Agent names:**
- `print-frappe-module-connector` — Frappe-specific module connector
  - Input: Frappe DocType spec + UI module spec
  - Output: Angular services, mocks, tenant interceptors
  - Reusable by any orchestrator (Full-Stack or standalone Frappe orchestrator)

**When to add `print-frappe-integration-orchestrator`:**
- Only when Full-Stack becomes too domain-specific for Frappe concerns
- When Frappe workflow orchestration is too complex for generic Full-Stack
- When ERPNext multi-module patterns emerge (Lead → Opportunity → Quote workflows)
- Estimated timeline: **Q2 2027** (after initial Frappe integration proves successful)

### Alternative Names (Ranked)

1. **`print-frappe-module-connector`** ✅ Lightweight, matches existing pattern
2. **`print-frappe-connector`** (too generic, could be confused with infrastructure)
3. **`print-frappe-integration-orchestrator`** (too heavy for a connector; better for future orchestrator role)
4. **`print-frappe-service-generator`** (unclear; sounds like BFF generator, not connector)

---

## 9. Implementation Path (Recommended)

### Phase 1: Minimal Integration (Near-term)

1. **Create `print-frappe-module-connector` agent**
   - Input: Frappe DocType spec + Angular component structure
   - Output: Service layer + mocks + tenant interceptor
   - ~200 lines of prompt, 400 lines of generated code per module

2. **Extend `print-full-stack-generator`**
   - Detect Frappe keywords in user request
   - Delegate to `frappe-specialist` for DocType generation
   - Delegate to new connector for service layer generation
   - Return integrated module

3. **Update steering** (`.kiro/steering/frappe-skills.md`)
   - Add agent routing rules
   - Document when to use Frappe + Full-Stack workflow

### Phase 2: Frappe Orchestrator (Future, if needed)

Only create `print-frappe-integration-orchestrator` when:
- Full-Stack integration becomes fragile or hard to extend
- Complex ERPNext workflows require specialized domain knowledge
- Multiple Frappe modules need choreography (Lead → Quote → Invoice)

---

## 10. Comparison Table

| Aspect | Extend Full-Stack (Rec.) | New Frappe Orchestrator | Do Nothing |
|---|---|---|---|
| **Effort** | ~40 hours (1 agent + Full-Stack extension) | ~60 hours (new agent + Full-Stack delegation) | 0 hours (manual glue code) |
| **Maintenance** | 1 new agent to maintain | 2 new agents to maintain | High manual overhead per module |
| **Extensibility** | Good (can add more Canvas modules) | Excellent (Frappe-specialized) | Poor (repeating patterns) |
| **Learning Curve** | Low (follows existing pattern) | Medium (new orchestrator pattern) | High (manual each time) |
| **Future-Proof** | Good for 2–3 years | Excellent long-term | Not viable at scale |
| **Risk** | Low (isolated change) | Medium (new orchestration) | High (manual errors) |

---

## 11. Findings Summary

### What We Know

1. **Existing agents are stateless and reusable** — they accept schemas, return contracts
2. **Full-Stack Generator already orchestrates** (BFF + UI + Connector) — precedent exists
3. **Module Connector pattern is proven** — connects arbitrary backend APIs to UIs
4. **Frappe Specialist can generate APIs** — just needs to export structured spec
5. **Forge's hard rules enforce multi-tenancy** — no manual tenant logic needed
6. **Steering can route requests** — keyword detection + agent delegation is built-in

### What We Don't Know (Yet)

- **Exact format of Frappe API spec** — depends on frappe-specialist implementation
- **Complexity of Frappe-specific interceptors** — may be more than generic tenant headers
- **ERPNext workflow requirements** — may need orchestrator later for state machines
- **Performance of delegating agents** — sub-agent latency + overhead

### Open Questions

1. Should `print-frappe-module-connector` be reusable by both Full-Stack and a future Frappe orchestrator?
   - **Answer:** Yes. Keep it independent so it can be called by multiple orchestrators.

2. Does Full-Stack know about Frappe, or does it stay domain-agnostic?
   - **Answer:** Full-Stack should stay generic. Frappe integration is "just" delegating to specialist + connector.

3. When do we build the Frappe Orchestrator?
   - **Answer:** After this initial integration proves the pattern works. Q2 2027 or when requests get complex.

---

## 12. Final Recommendation

### Decision

**Create `print-frappe-module-connector` agent (lightweight connector).**  
**Extend `print-full-stack-generator` to delegate to `frappe-specialist` + connector.**  
**Do NOT create a separate Frappe orchestrator yet.**

### Rationale

1. **Minimal scope:** One new agent, one extension to existing agent
2. **Proven pattern:** Reuses Full-Stack's delegation model
3. **Low risk:** Isolated change, easy to test, easy to roll back
4. **Future-proof:** Easy to extract to orchestrator if complexity grows
5. **Faster delivery:** 2–3 weeks vs. 4–6 weeks for full orchestrator

### Next Steps

1. Define `print-frappe-module-connector` spec (input/output contract)
2. Build the agent with Frappe-aware Angular service generation
3. Update Full-Stack to route Frappe requests
4. Test end-to-end: DocType → API → Angular Service → Mock
5. Document in steering rules and agent index

---

**End of Analysis**
