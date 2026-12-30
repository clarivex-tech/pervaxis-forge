# Frappe HRMS and CRM Integration Feasibility Assessment
## For Pervaxis Forge Architecture

**Version:** 1.0  
**Date:** January 2027  
**Classification:** Internal  
**Scope:** Analysis and documentation only. No implementation or infrastructure changes.  
**Recommendation Status:** PENDING (pending decision on scope and additional investigation)

---

## Executive Summary

This assessment evaluates whether Frappe HRMS and Frappe CRM can be integrated as reusable business capabilities within Pervaxis verticals, following Forge's architecture patterns and leveraging the existing Identity Management foundation.

**Key Findings:**

| Dimension | HRMS | CRM | Status |
|---|---|---|---|
| **Framework compatibility** | ⚠️ Moderate conflict | ⚠️ Moderate conflict | Frappe's monolithic architecture diverges from Pervaxis polyrepo + microservices patterns |
| **Multi-tenancy model** | ✅ Partial support | ✅ Partial support | Frappe's tenant isolation is at database level; Pervaxis requires row-level + application-level |
| **Identity integration** | ⚠️ Requires bridging | ⚠️ Requires bridging | Frappe uses its own user model; AWS Cognito + Frappe user sync needed |
| **API-driven consumption** | ✅ Available | ✅ Available | Frappe REST API exists; suitable for BFF integration pattern |
| **Angular UI integration** | ❌ Not recommended | ❌ Not recommended | Frappe's web UI is tight coupling; microfrontend pattern breaks |
| **Deployment model** | ⚠️ Operational cost | ⚠️ Operational cost | Frappe Cloud or self-hosted; AWS infrastructure divergence |
| **Data isolation** | ⚠️ Requires enforcement | ⚠️ Requires enforcement | Frappe's document-level permissions insufficient for Pervaxis security model |
| **Customization / versioning** | ⚠️ High coupling risk | ⚠️ High coupling risk | Frappe upgrades can break customizations; versioning overhead |

**Provisional Go/No-Go Recommendations:**

| Capability | Recommendation | Rationale | Confidence |
|---|---|---|---|
| **Frappe HRMS as backend service (BFF pattern)** | CONDITIONAL GO | Can work via REST API + BFF layer. Requires: identity bridge, multi-tenancy enforcement, operation overhead. | 65% |
| **Frappe CRM as backend service (BFF pattern)** | CONDITIONAL GO | Can work via REST API + BFF layer. Requires: identity bridge, multi-tenancy enforcement, operation overhead. | 65% |
| **Frappe HRMS with Angular UI integration** | NO-GO | Tight coupling to Frappe's web UI breaks Pervaxis microfrontend strategy. | 95% |
| **Frappe CRM with Angular UI integration** | NO-GO | Tight coupling to Frappe's web UI breaks Pervaxis microfrontend strategy. | 95% |
| **Frappe as central tenant-aware platform** | NO-GO | Frappe's architecture is single-purpose, not multi-domain. Operational silos conflict with Pervaxis goals. | 85% |

**Cost-Benefit Assessment:**

| Scenario | Setup Effort | Ongoing Ops | Risk | Recommendation |
|---|---|---|---|---|
| Frappe HRMS only, BFF-only consumption | Medium | Medium | Medium | Try as pilot; vet identity bridge first |
| Frappe CRM only, BFF-only consumption | Medium | Medium | Medium | Try as pilot; vet identity bridge first |
| Both HRMS + CRM, unified identity | High | High | High | Requires significant platform work first |
| Frappe as central "platform" | Very High | Very High | Very High | DO NOT ATTEMPT |

---

## Table of Contents

1. [Assessment Methodology](#1-assessment-methodology)
2. [Pervaxis Architecture Review](#2-pervaxis-architecture-review)
3. [Frappe Framework Overview](#3-frappe-framework-overview)
4. [Multi-Tenancy Assessment](#4-multi-tenancy-assessment)
5. [Identity Management Integration](#5-identity-management-integration)
6. [API Integration Patterns](#6-api-integration-patterns)
7. [UI Integration Assessment](#7-ui-integration-assessment)
8. [AWS Deployment & Infrastructure](#8-aws-deployment--infrastructure)
9. [Data Isolation & Security](#9-data-isolation--security)
10. [Customization & Versioning](#10-customization--versioning)
11. [Operational Model](#11-operational-model)
12. [Architectural Conflicts & Gaps](#12-architectural-conflicts--gaps)
13. [Recommended Integration Approach](#13-recommended-integration-approach)
14. [Prerequisites & Dependencies](#14-prerequisites--dependencies)
15. [Risk Assessment & Mitigation](#15-risk-assessment--mitigation)
16. [Go/No-Go Recommendations](#16-gono-go-recommendations)
17. [Next Steps](#17-next-steps)

---

## 1. Assessment Methodology

### 1.1 Scope

**In Scope:**
- Frappe Framework architecture and design patterns
- Frappe HRMS and Frappe CRM as discrete applications
- Multi-tenancy and data isolation models
- API and integration capabilities
- Identity and authentication mechanisms
- AWS infrastructure requirements and costs
- Angular UI integration possibilities
- Operational overhead and ongoing maintenance

**Out of Scope:**
- Detailed pricing analysis (high variance across deployment models)
- Performance benchmarking (no live systems to test)
- Full security audit (requires dedicated penetration testing)
- Specific customization requirements (domain-specific decision)

### 1.2 Information Sources

- Pervaxis Forge architecture documents (FORGE_TECHNICAL_SPECIFICATION.md, FORGE_MULTITENANCY_V1_SPEC.md, IDENTITY_FOUNDATION_*.md)
- Pervaxis Identity Foundation design (Phase 0 Revised, Cognito integration strategy)
- Frappe public documentation and open-source repositories
- Frappe Cloud deployment model analysis
- Known Frappe integration patterns from community discussions

### 1.3 Limitations

- **No live Frappe deployment to test**: Assessment based on documentation and architecture review, not hands-on verification
- **Frappe version assumed**: Analysis assumes Frappe v15/v16 (latest stable); earlier versions may have different capabilities
- **No end-to-end proof of concept**: Identity bridge and multi-tenancy enforcement not prototyped
- **Limited visibility into Frappe internals**: Some technical details inferred from public APIs and community patterns

---

## 2. Pervaxis Architecture Review

### 2.1 Core Principles

Pervaxis Forge is built on these foundational principles:

| Principle | Implementation | Implication for Frappe |
|---|---|---|
| **Vertical-First** | All service generation within registered vertical; vertical context (cloud, GitHub, environments) pre-loaded | Frappe would need to become a vertical-aware capability, not a standalone service |
| **Polyrepo** | Each service = separate GitHub repository | Frappe's monolithic codebase contradicts this; would need wrapper architecture |
| **Deterministic Generation** | Same manifest = identical output every time | Frappe customizations are imperative, breaking determinism |
| **Admin-Only Access** | Forge is internal platform tool | Frappe HRMS/CRM are end-user tools; different consumption patterns |
| **Multi-Tenant at Application Level** | Tenant resolved from Cognito JWT claim, enforced in application code + database | Frappe uses database-level company field; insufficient for Pervaxis security model |
| **BFF Pattern** | Backend for Frontend; REST/GraphQL API consumed by independent UI | Frappe is tightly coupled to its UI; breaking this requires API-only consumption |
| **Infrastructure-as-Code** | Terraform + AWS CDK; generated services leverage Genesis modules | Frappe is an application, not infrastructure; different deployment model |
| **Scalability through Composition** | 8 Genesis backend modules + 14 Canvas UI modules = ~112 combinations | Frappe is a monolithic application; limited composability |

### 2.2 Multi-Tenant Architecture (Current State)

Pervaxis multi-tenancy design (from FORGE_MULTITENANCY_V1_SPEC.md):

```
┌─────────────────────────────────────────────────────────────┐
│ Identity Layer: AWS Cognito                                 │
│ ├─ One user pool per vertical (tenant-aware)                │
│ ├─ Pre-token Lambda: injects tenant_id claim                │
│ └─ Tenant GUID in custom:tenant_id user attribute           │
└──────────────────┬──────────────────────────────────────────┘
                   │ Access Token (tenant_id claim)
┌──────────────────▼──────────────────────────────────────────┐
│ Application Layer: REST API (C#/.NET)                        │
│ ├─ Validates JWT signature + tenant_id claim                │
│ ├─ Establishes IDisposable TenantScope                       │
│ ├─ All queries include TenantId predicate                    │
│ └─ 403 on missing/invalid tenant                            │
└──────────────────┬──────────────────────────────────────────┘
                   │
┌──────────────────▼──────────────────────────────────────────┐
│ Database Layer: PostgreSQL (Shared Schema)                   │
│ ├─ Composite key: (TenantId, EntityId)                       │
│ ├─ EF Core Named Filters: tenant isolation at ORM level      │
│ ├─ Row-level tenant predicate on all queries                 │
│ └─ Soft-delete enforcement                                  │
└─────────────────────────────────────────────────────────────┘
```

**Key Properties:**
- **One database** shared across all tenants (cost-efficient)
- **Row-level isolation** via (TenantId, Id) composite key
- **Application-enforced** tenant validation (not SQL RLS)
- **Token-based** tenant identity (not header-based; prevents spoofing)
- **Strict scope** lifecycle (nesting allowed, tenant-switching blocked)

### 2.3 Identity Management Foundation

From IDENTITY_FOUNDATION_INDEX.md:

**Current Implementation:**
- AWS Cognito as identity authority
- Pre-token Lambda for tenant claim injection
- One tenant per user (N:1 model)
- Tenant assignment in Cognito user attributes (custom:tenant_id)
- Access token validates in every request

**Future Enhancements (Phase 2+):**
- Frappe HRMS data sync (users, roles, departments)
- Cross-tenant administrative access (later phase)
- Multiple tenants per user (later phase)

**Critical Point:** Current design is **single-tenant per user** and **Cognito-authoritative**. Frappe user model is separate.

### 2.4 BFF (Backend for Frontend) Pattern

Generated REST services follow this pattern:

```
┌──────────────────────┐
│   Angular Web App    │
│   (Monolith/MFE)     │
└──────────┬───────────┘
           │ HTTP REST
┌──────────▼───────────────────┐
│  BFF Layer (.NET)             │
│ ┌────────────────────────┐    │
│ │ HTTP API Endpoints     │    │
│ │ (Controller + Service) │    │
│ └────────────┬───────────┘    │
│              │                │
│ ┌────────────▼───────────┐    │
│ │ Database Layer         │    │
│ │ (EF Core Repository)   │    │
│ └────────────────────────┘    │
└──────────────────────────────┘
     (Optional: Genesis modules)
```

**Properties:**
- **Single responsibility**: One vertical × One service type = One repository
- **API-first**: All behavior expressed through REST endpoints
- **Database-local**: Each BFF owns its schema
- **Tenant-aware**: Every endpoint enforces tenant from JWT

### 2.5 Vertical Concept

A vertical is a business domain with:
- **One AWS account**
- **One GitHub organization**
- **One Cognito user pool**
- **Multiple services** (REST, Angular Shell, Angular MFEs)
- **Shared environment naming** (test, accp, prod)

Example: **Clarivolt** vertical
- AWS Account: 123456789012 (Clarivolt's account)
- GitHub Org: clarivolt-tech
- Cognito Pool: us-east-1_XXXXX (Clarivolt users)
- Services: clarivolt-intake-service, clarivolt-validation-service, clarivolt-ui-shell, clarivolt-reporting-mfe

---

## 3. Frappe Framework Overview

### 3.1 Architecture (High-Level)

Frappe is a full-stack web application framework built on:

```
┌─────────────────────────────────────┐
│   Frappe UI (Desk + Portal)         │
│   - Vue.js (Desk), custom (Portal)  │
│   - Tightly coupled to backend      │
└──────────────────┬──────────────────┘
                   │ HTTP RPC-style
┌──────────────────▼──────────────────┐
│   Frappe Server (Python Flask)      │
│   ├─ DocType ORM (Document Model)   │
│   ├─ Permission Engine              │
│   ├─ Workflow State Machine          │
│   └─ Built-in REST API (generic)    │
└──────────────────┬──────────────────┘
                   │
┌──────────────────▼──────────────────┐
│   Database Layer                    │
│   ├─ MariaDB / MySQL (default)      │
│   ├─ PostgreSQL (supported)         │
│   └─ SQLite (dev only)              │
└─────────────────────────────────────┘
```

### 3.2 Multi-Tenancy Model in Frappe

Frappe's native multi-tenancy (from Frappe Cloud):

```
┌────────────────────────────────────────┐
│  Frappe Instance (Python app)          │
│                                        │
│  ┌──────────────────────────────────┐  │
│  │  Tenant A                        │  │
│  │  ├─ company field               │  │
│  │  ├─ User Permissions            │  │
│  │  └─ Document-level rules        │  │
│  └──────────────────────────────────┘  │
│                                        │
│  ┌──────────────────────────────────┐  │
│  │  Tenant B                        │  │
│  │  ├─ company field               │  │
│  │  ├─ User Permissions            │  │
│  │  └─ Document-level rules        │  │
│  └──────────────────────────────────┘  │
│                                        │
└────────────────────────────────────────┘
     (Both share same MariaDB database)
```

**How Frappe Isolates Tenants:**
1. **Company field**: Most DocTypes have a Company link (FK relationship)
2. **User Permissions**: Role-based access control per document
3. **Session token**: User is assigned a company on login
4. **Filter on read**: "Show only Company=X documents"

**Critical Limitation:** Isolation is **document-level**, not **row-level**. A database query without proper Company filter returns data from all companies.

### 3.3 Frappe HRMS (Human Resource Management System)

**Purpose:** Complete HR platform (recruiting, employees, attendance, payroll, etc.)

**Key DocTypes:**
- Employee, Department, Designation, Job Title
- Attendance, Leave, Leave Application, Leave Allocation
- Salary Structure, Salary Slip, Payroll Entry
- Recruitment: Job Opening, Job Applicant, Job Offer
- Performance: Appraisal, Goal

**Integration Points:**
- REST API (read/create/update/delete documents)
- Webhook system (trigger workflows on document events)
- Custom scripts (Python in DocType)

**Identity Model:**
- Frappe users (email-based)
- Role assignments (HR-Manager, HR-User, Employee)
- Company assignment per user
- No integration with external IdP (AWS Cognito, Azure AD)

**UI:**
- Frappe Desk (Vue.js-based admin interface)
- Portal views (custom HTML for self-service)
- Heavily coupled to DocType model

### 3.4 Frappe CRM (Customer Relationship Management)

**Purpose:** Sales, opportunity, and customer management

**Key DocTypes:**
- Lead, Customer, Contact, Address
- Opportunity, Deal, Quote, Order
- Activity, Note, Call
- Territory, Sales Stage, Lead Source

**Similar characteristics to HRMS:**
- Same architecture (DocType ORM, Flask server, Vue.js UI)
- Document-level multi-tenancy via Company field
- REST API availability
- No external IdP integration
- Tight UI coupling

---

## 4. Multi-Tenancy Assessment

### 4.1 Comparison: Pervaxis vs. Frappe

| Aspect | Pervaxis | Frappe | Gap |
|---|---|---|---|
| **Authority** | AWS Cognito (token-based) | Frappe user store (session-based) | Identity source mismatch |
| **Isolation Level** | Row-level (TenantId predicate) | Document-level (Company FK) | Frappe insufficient for Pervaxis security model |
| **Enforcement** | Application code + EF filters | SQL queries + user permissions | Perpaxis stricter; Frappe permissive |
| **Tenant ID** | GUID in JWT claim | String (Company Name) | Different identifiers |
| **User Assignment** | 1:1 (one tenant per user) | N:1 (one user, multiple companies) | Frappe more flexible; conflicts with Perpaxis model |
| **Database** | Shared schema, (TenantId, Id) keys | Shared schema, company field | Similar but incompatible key structure |
| **Session Lifetime** | Token expiry (< 1 hour) | Session cookie (hours/days) | Different trust boundaries |
| **Tenant Switching** | Blocked (rejected if different tenant) | Allowed (user can switch companies) | Perpaxis stricter for security |

### 4.2 Bridging Multi-Tenancy

**To use Frappe as a backend service in Pervaxis:**

**Option A: Identity Bridge (Recommended)**

```
┌─────────────────────────────────────────────────┐
│  REST API (C#)                                  │
│  ├─ Extract tenant_id from JWT                  │
│  ├─ Lookup Frappe company for tenant            │
│  └─ Call Frappe API with service account token  │
└────────────────────┬────────────────────────────┘
                     │ (Frappe service account)
┌────────────────────▼────────────────────────────┐
│  Frappe Instance                                │
│  ├─ Receives company context                    │
│  ├─ Applies document-level filters              │
│  └─ Returns company-scoped data                 │
└─────────────────────────────────────────────────┘
```

**Service Account Requirements:**
- Create one Frappe user per vertical (e.g., `clarivolt-service@...)
- Assign roles: limited to read/write specific DocTypes
- API token (Frappe generates Bearer token)
- Store token in AWS Secrets Manager

**Validation Steps:**
- BFF receives tenant_id from JWT
- BFF queries tenant → Frappe company mapping
- BFF calls Frappe API, passes company context
- Frappe applies document filters (Company=X)
- BFF validates returned data includes correct company (defense-in-depth)

**Challenges:**
- Maintains two user models (Cognito + Frappe)
- Synchronization required: tenant creation → Frappe company + service user creation
- If Frappe user/company logic changes, BFF must adapt
- No automatic tenant provisioning; manual step needed

**Option B: User Sync (High Effort)**

Synchronize Cognito users into Frappe on login:
- Extract user info from Cognito token
- Check if user exists in Frappe
- If not, create Frappe user + assign company
- If yes, verify company assignment matches tenant

**Advantages:**
- Frappe sees "real" users, not just service account
- Frappe audit logs show actual user actions
- Easier role assignment per user

**Disadvantages:**
- Significant operational overhead
- Schema mismatch: Frappe assumes email is unique key; Cognito uses sub
- Sync failures between systems create inconsistency
- Real-time vs. eventual consistency trade-offs

### 4.3 Recommendation for Multi-Tenancy

**Use Option A (Identity Bridge with Service Account) for pilot:**

1. **Why Option A:**
   - Simpler to implement (no user sync logic)
   - Clearer separation of concerns (Cognito = auth, Frappe = business logic)
   - Easier to reason about security (one service account = one company)
   - Reversible (stop calling Frappe = clean exit)

2. **Trade-offs:**
   - Frappe audit logs show service account, not actual users
   - Requires mapping table (Pervaxis TenantId ↔ Frappe Company)
   - Service account permissions must be carefully scoped

3. **Future Evolution (Phase 2):**
   - If pilot succeeds, invest in user sync for better audit trails
   - Implement bi-directional sync (Frappe → Cognito for new employees)
   - Add multi-company per tenant if business requires it

---

## 5. Identity Management Integration

### 5.1 Current State

**Perpaxis Identity Foundation (Phase 0 Revised):**
- AWS Cognito is authoritative identity source
- Pre-token Lambda enriches access token with `tenant_id` claim
- Perpaxis services validate JWT and extract tenant
- One tenant per user (session-level)

**Frappe Identity Model:**
- Email-based user store (Frappe database)
- Roles and permissions stored in Frappe
- Session token (cookie-based)
- Company field for multi-tenancy

### 5.2 Integration Points

**At REST API (BFF) Layer:**

```
Incoming Request: GET /api/employees
├─ Extract JWT from Authorization header
├─ Validate JWT (issuer, signature, expiry)
├─ Extract tenant_id claim
├─ Establish TenantScope (from Perpaxis code)
├─ Lookup TenantId → Frappe Company mapping
├─ Call Frappe API with Company context
│  └─ Frappe service account authenticates to Frappe
│  └─ Frappe applies Company filter
├─ Receive response (employees from Company=X only)
├─ Return to client (tenant-scoped data)
└─ Exit TenantScope
```

**Service Account Setup:**

```csharp
// At vertical enrollment
var frappeCompany = await frappeClient.CreateCompanyAsync(vertical.DisplayName);
var frappeServiceUser = await frappeClient.CreateUserAsync(
    email: $"service-{vertical.Slug}@internal",
    roles: new[] { "Employee", "HR-Manager" },
    company: frappeCompany.Name
);
var apiToken = frappeServiceUser.ApiToken; // Frappe generates token
await secretsManager.StoreAsync($"frappe/{vertical.Slug}/service-token", apiToken);

// In TenantId → Company mapping table
INSERT INTO FrappeTenantMapping (TenantId, FrappeCompany, FrappeServiceUser)
VALUES (GUID, frappeCompany.Name, frappeServiceUser.Email);
```

**At Request Time:**

```csharp
[HttpGet("/api/employees")]
[Authorize]
public async Task<IActionResult> GetEmployees()
{
    var tenantId = User.FindFirst("tenant_id")?.Value;
    using var scope = tenantScopeFactory.BeginScope(new TenantId(tenantId));
    
    // Map tenant to Frappe company
    var mapping = await mappingRepository.GetAsync(tenantId);
    if (mapping == null) return Forbid();
    
    // Call Frappe with service token (from Secrets Manager)
    var frappeToken = await secretsManager.GetAsync($"frappe/{vertical.Slug}/service-token");
    var employees = await frappeClient.GetEmployeesAsync(
        company: mapping.FrappeCompany,
        authToken: frappeToken
    );
    
    // Map Frappe documents → DTO
    var dtos = employees.Select(e => new EmployeeDto { ... }).ToList();
    return Ok(dtos);
}
```

### 5.3 Identity Bridging Challenges

**Challenge 1: User Attribute Mismatch**
- Cognito: `sub` (unique subject ID), `email`, `custom:tenant_id`
- Frappe: `email` (unique), `name` (auto-generated), `company` (FK)
- **Impact**: No natural join key between systems; must maintain mapping table
- **Mitigation**: Create TenantId ↔ FrappeCompany mapping at enrollment time

**Challenge 2: Credential Management**
- Frappe API tokens are long-lived (no expiry)
- Frappe generates tokens, not Perpaxis
- **Impact**: Tokens stored in Secrets Manager; rotation requires manual intervention
- **Mitigation**: Implement token rotation policy (re-create token quarterly, store new one)

**Challenge 3: Role Authorization**
- Frappe roles: "HR-Manager", "HR-User", "Employee"
- Perpaxis roles: "PlatformAdmin", "TenantAdmin", "TenantUser"
- **Impact**: Mismatch requires translation layer
- **Options**:
  - Option A: Perpaxis roles only (ignore Frappe roles)
  - Option B: Frappe roles only (Perpaxis trusts Frappe)
  - Option C: Hybrid (Perpaxis roles override Frappe)
- **Recommendation**: Option A for pilot (Perpaxis as authority)

**Challenge 4: Tenant Assignment at Signup**
- Cognito handles signup (Frappe pool not involved)
- Frappe company must exist before BFF can call Frappe
- **Impact**: Timing issue; Frappe data available only after setup completes
- **Mitigation**: Synchronous enrollment: Create company → User provisioned → JWT issued

### 5.4 Recommendation

**Implement Identity Bridge (Service Account Model) for Pilot:**

1. **At Vertical Enrollment:**
   - Enumerate Frappe companies to assign to this vertical
   - Create Frappe service account (or reuse existing one)
   - Store mapping (TenantId ↔ FrappeCompany) in BFF database
   - Store Frappe API token in AWS Secrets Manager

2. **At Request Time:**
   - Extract tenant_id from JWT
   - Lookup FrappeCompany for tenant
   - Call Frappe API with service account token
   - Apply tenant-scoped filtering (defense-in-depth)

3. **Future Evolution:**
   - User sync (Phase 2) for better audit trails
   - Frappe role mapping (Phase 2) for granular permissions
   - Multi-company support per tenant (Phase 3+)

---

## 6. API Integration Patterns

### 6.1 Frappe REST API Capabilities

Frappe provides a generic REST API for all DocTypes:

```
GET    /api/resource/{doctype}              # List documents
POST   /api/resource/{doctype}              # Create document
GET    /api/resource/{doctype}/{id}         # Get document
PUT    /api/resource/{doctype}/{id}         # Update document
DELETE /api/resource/{doctype}/{id}         # Delete document
```

**Example:**
```bash
GET /api/resource/Employee?filters={"company": "Clarivolt"}
Authorization: Bearer <service_token>
```

**Strengths:**
- Zero configuration needed; every DocType automatically exposed
- Standard HTTP methods (REST-ful)
- Filtering, sorting, pagination supported
- Webhooks available for event-driven integration

**Limitations:**
- Generic API: responses include all fields, no data transfer optimization
- No GraphQL (though community implementations exist)
- Filtering syntax is Frappe-specific (not standard)
- No built-in rate limiting (self-service installation concern)
- No versioning (API changes can break clients)

### 6.2 Recommended BFF Integration Pattern

**Approach: REST API → BFF Translation Layer**

```
┌─────────────────┐
│  Angular Client │
└────────┬────────┘
         │ GET /api/employees (Perpaxis format)
┌────────▼─────────────────────────────────────┐
│  Perpaxis REST API (C#)                       │
│  ┌─────────────────────────────────────────┐  │
│  │ [HttpGet("/api/employees")]             │  │
│  │  Tenant validation                      │  │
│  │  Call Frappe API (filtered by company)  │  │
│  │  Map to Perpaxis DTO format             │  │
│  │  Return to client                       │  │
│  └─────────────────────────────────────────┘  │
└────────┬─────────────────────────────────────┘
         │ GET /api/resource/Employee?filters=...
┌────────▼─────────────────────────────────────┐
│  Frappe Instance (Python)                    │
│  ├─ Authenticate service account             │
│  ├─ Apply company filter                     │
│  ├─ Return JSON response                     │
│  └─ Frappe handles permission checks         │
└──────────────────────────────────────────────┘
```

**Benefits:**
- **Abstraction**: Angular calls Perpaxis format; BFF translates to Frappe format
- **Caching**: BFF can cache Frappe responses (reduce load)
- **Validation**: BFF re-validates tenant (defense-in-depth)
- **Versioning**: BFF API versioning independent of Frappe
- **Future flexibility**: Easy to swap Frappe for different backend

**Implementation Example:**

```csharp
// IFrappeClient (Genesis Integrations library, exists already)
public interface IFrappeClient
{
    Task<List<FrappeDocument>> GetAsync(string doctype, Dictionary<string, string> filters);
    Task<FrappeDocument> CreateAsync(string doctype, Dictionary<string, object> data);
    Task<FrappeDocument> UpdateAsync(string doctype, string docId, Dictionary<string, object> data);
    Task DeleteAsync(string doctype, string docId);
}

// BFF Service Layer
public class EmployeeService
{
    private readonly IFrappeClient frappeClient;
    private readonly ITenantContext tenantContext;
    private readonly IFrappeTenantMapper tenantMapper;

    public async Task<List<EmployeeDto>> GetEmployeesAsync()
    {
        var company = await tenantMapper.GetFrappeCompanyAsync(tenantContext.TenantId);
        
        var filters = new Dictionary<string, string>
        {
            { "company", company }
        };
        
        var frappeEmployees = await frappeClient.GetAsync("Employee", filters);
        return frappeEmployees
            .Select(e => new EmployeeDto
            {
                Id = e.Name,
                FirstName = e.Data["first_name"],
                LastName = e.Data["last_name"],
                Department = e.Data["department"],
                Company = e.Data["company"],
                // ... additional mapping
            })
            .ToList();
    }
}

// REST Endpoint
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EmployeeController : ControllerBase
{
    private readonly EmployeeService employeeService;

    [HttpGet]
    public async Task<ActionResult<List<EmployeeDto>>> Get()
    {
        using var scope = tenantScopeFactory.BeginScope(tenantContext.TenantId);
        var employees = await employeeService.GetEmployeesAsync();
        return Ok(employees);
    }
}
```

### 6.3 Webhook Integration (Event-Driven)

Frappe supports webhooks on document events:

```python
# Frappe webhook configuration
{
    "doctype": "Employee",
    "event": "after_save",  # or after_insert, after_delete, etc.
    "webhook_url": "https://bff.clarivolt.internal/api/frappe-webhooks/employee-updated",
    "payload": "...",
    "condition": "..."
}
```

**Use Case: Sync employee data to Perpaxis cache**
- Frappe publishes: "Employee updated"
- BFF receives webhook call
- BFF updates cache / triggers analytics
- BFF returns 200 OK

**Challenges:**
- Frappe webhooks not tenant-aware (bare calls, no JWT)
- Requires API key / secret authentication (additional credential)
- Webhook delivery not guaranteed (best-effort)

**Recommendation:** Use for non-critical workflows only (cache invalidation, analytics). Do not use for primary data sync.

### 6.4 Recommendation for API Integration

**Use Frappe REST API via BFF Translation Layer:**

1. **For Reads:**
   - BFF translates Perpaxis requests to Frappe format
   - Apply tenant filter (company) at BFF layer
   - Map Frappe response to Perpaxis DTO

2. **For Writes:**
   - BFF validates request (Perpaxis schema)
   - Translate to Frappe format
   - Call Frappe create/update/delete
   - Translate response back to Perpaxis format

3. **For Events:**
   - Configure Frappe webhooks (non-critical workflows only)
   - Secure webhook endpoint with API key
   - Use for cache invalidation / analytics

4. **Versioning:**
   - BFF maintains Perpaxis v1 API
   - Frappe API changes absorbed in BFF layer
   - No breaking changes to Angular clients

---

## 7. UI Integration Assessment

### 7.1 Frappe's UI Architecture

**Frappe Desk (Admin Interface):**
- Vue.js-based single-page app
- Tightly coupled to DocType model
- Automatic CRUD forms generated from DocType schema
- Workflow state machine UI
- Heavily branded with Frappe aesthetics

**Frappe Portal (Self-Service):**
- Custom HTML templates
- Less opinionated than Desk
- Still requires Frappe styling/conventions

### 7.2 Perpaxis UI Architecture

**Current Implementation (from FORGE_BLUEPRINT_UI.md):**
- Angular 21 (standalone components, Signals)
- Angular Material for UI components
- Microfrontend (MFE) pattern for scalability
- BFF-consumed (REST API only)
- Perpaxis Canvas platform library

**Perpaxis Principles:**
- UI independent from backend service (polyrepo)
- Reusable components (Canvas library)
- Microfrontend composition (Shell + MFEs)
- Backend-agnostic (can consume any REST API)

### 7.3 Integration Scenarios

**Scenario A: Embed Frappe Desk in Angular Shell (NOT RECOMMENDED)**

```
┌──────────────────────────────────────┐
│  Angular Shell (Perpaxis)            │
│  ┌────────────────────────────────┐  │
│  │  Navigation                    │  │
│  │  ┌───────────────────────────┐ │  │
│  │  │ Frappe Desk (iframe)      │ │  │
│  │  │ ├─ Vue.js app             │ │  │
│  │  │ ├─ Frappe styling         │ │  │
│  │  │ ├─ All Frappe forms       │ │  │
│  │  └───────────────────────────┘ │  │
│  │  ┌───────────────────────────┐ │  │
│  │  │ Other Angular MFEs        │ │  │
│  │  │ (Material Design)         │ │  │
│  │  └───────────────────────────┘ │  │
│  └────────────────────────────────┘  │
└──────────────────────────────────────┘
```

**Problems:**
- **Styling conflict**: Frappe Desk (classic web styling) + Angular Material (modern design)
- **User confusion**: Two different UIs, workflows, interaction patterns
- **Iframe overhead**: Performance, security (postMessage complexity)
- **Responsive issues**: Different responsive approaches
- **Deep linking fails**: Each system maintains separate routing
- **Single sign-on complex**: Frappe session separate from Perpaxis JWT
- **Maintenance nightmare**: Any Frappe update affects iframe behavior

**Scenario B: Build Perpaxis UI Consuming Frappe API (RECOMMENDED)**

```
┌──────────────────────────────────────┐
│  Angular Monolith / MFE              │
│  (Perpaxis UI, Angular Material)     │
│  ┌────────────────────────────────┐  │
│  │ Domain Service (EmployeeDomain)│  │
│  │ ├─ State (Signals)             │  │
│  │ ├─ HTTP calls to BFF API       │  │
│  │ └─ Business logic              │  │
│  └────────────┬───────────────────┘  │
│               │ REST HTTP            │
│  ┌────────────▼───────────────────┐  │
│  │ BFF Translation Layer          │  │
│  │ (Frappe calls + mapping)       │  │
│  └────────────┬───────────────────┘  │
│               │ Frappe API           │
└───────────────┼──────────────────────┘
                │
        ┌───────▼────────┐
        │ Frappe Instance│
        └────────────────┘
```

**Benefits:**
- **Unified design**: All UIs follow Angular Material + Perpaxis Canvas
- **Independent development**: UI team controls UX without Frappe constraints
- **Responsive by default**: Angular Material is mobile-first
- **Deep linking works**: Angular routing = standard browser navigation
- **Single sign-on**: JWT from Cognito used everywhere
- **Testable**: UI tests mock BFF endpoints; no dependency on Frappe
- **Future-proof**: Easy to swap backend (Frappe → different system)

**Example: Employee List Component**

```typescript
// employee.domain.ts (Domain service)
@Injectable()
export class EmployeeDomain {
  private http = inject(HttpClient);
  private employees = signal<Employee[]>([]);

  loadEmployees() {
    this.http.get<Employee[]>('/api/employees').subscribe(
      data => this.employees.set(data)
    );
  }

  employees$ = this.employees.asReadonly();
}

// employee-list.component.ts
@Component({
  selector: 'app-employee-list',
  template: `
    <table mat-table [dataSource]="employeeDomain.employees$()">
      <ng-container matColumnDef="name">
        <th mat-header-cell>Name</th>
        <td mat-cell>{{ element.firstName }} {{ element.lastName }}</td>
      </ng-container>
      <!-- ... more columns -->
    </table>
  `
})
export class EmployeeListComponent {
  employeeDomain = inject(EmployeeDomain);
}
```

**BFF Endpoint (C# / ASP.NET Core):**

```csharp
[HttpGet("/api/employees")]
[Authorize]
public async Task<ActionResult<List<EmployeeDto>>> GetEmployees(
    [FromQuery] int page = 1, 
    [FromQuery] int pageSize = 50)
{
    using var scope = tenantScopeFactory.BeginScope(tenantContext.TenantId);
    
    var tenantId = User.FindFirst("tenant_id")?.Value;
    var company = await frappeMapper.GetFrappeCompanyAsync(tenantId);
    
    var employees = await frappeClient.GetAsync("Employee", 
        filters: new { company }
    );
    
    return Ok(employees.Select(e => new EmployeeDto
    {
        Id = e.Name,
        FirstName = e.Data["first_name"]?.ToString(),
        LastName = e.Data["last_name"]?.ToString(),
        Department = e.Data["department"]?.ToString(),
    }).ToList());
}
```

### 7.4 Recommendation for UI Integration

**Build Native Perpaxis Angular UI Consuming Frappe via BFF API:**

**Why not embed Frappe:**
- Perpetual styling/UX conflicts
- Breaks Perpaxis microfrontend strategy
- Difficult to maintain as Frappe updates
- Poor user experience (two systems, different workflows)

**Why native Angular:**
- Consistent design language
- Responsive and accessible by default
- Testable and maintainable
- Aligns with Perpaxis architecture
- Future-proof (can replace Frappe backend without UI changes)

**Implementation Steps:**
1. Create Angular monolith or MFE for HRMS features
2. Define DTOs (Employee, Department, Leave, etc.)
3. Create domain services (HTTP + Signals)
4. Build Material Design components
5. BFF translates Angular requests to Frappe API calls
6. Done (UI decoupled from Frappe)

---

## 8. AWS Deployment & Infrastructure

### 8.1 Frappe Deployment Options

**Option 1: Frappe Cloud (SaaS)**
- Managed by Frappe (updates, backups, scaling)
- Multi-tenant shared infrastructure
- Cost: $50-500+/month per tenant (varies by features)
- Pros: No operations overhead
- Cons: Limited customization, vendor lock-in, data residency concerns

**Option 2: Self-Hosted on AWS (IaC)**
- EC2 (compute) + RDS (MariaDB/PostgreSQL) + S3 (files)
- Perpaxis owns infrastructure + operations
- Cost: ~$100-500/month (varies by workload)
- Pros: Full control, data residency, customizable
- Cons: Operational overhead (patches, scaling, backups)

**Option 3: Container (Docker on ECS/EKS)**
- Frappe Docker image + RDS
- Perpaxis owns container orchestration
- Cost: ~$150-600/month (varies by sizing)
- Pros: Scalable, CI/CD friendly
- Cons: Container-specific Frappe considerations (startup time, initialization)

### 8.2 Infrastructure Requirements

**Minimum Setup (Test Environment):**
```
┌─────────────────────────────────┐
│  AWS                             │
│  ┌────────────────────────────┐  │
│  │  EC2 t3.medium (Frappe)    │  │
│  │  - CPU: 2 vCPU             │  │
│  │  - Memory: 4 GB            │  │
│  │  - Storage: 100 GB EBS     │  │
│  └────────────────────────────┘  │
│  ┌────────────────────────────┐  │
│  │  RDS db.t3.micro           │  │
│  │  - PostgreSQL 15           │  │
│  │  - 20 GB storage           │  │
│  │  - Multi-AZ: false         │  │
│  └────────────────────────────┘  │
│  ┌────────────────────────────┐  │
│  │  S3 Bucket (Files)         │  │
│  │  - Standard storage        │  │
│  │  - 100 GB initial          │  │
│  └────────────────────────────┘  │
└─────────────────────────────────┘
  Estimated cost: ~$150/month
```

**Production Setup (Multi-Tenant):**
```
┌──────────────────────────────────────┐
│  AWS                                 │
│  ┌────────────────────────────────┐  │
│  │  Auto-Scaling Group            │  │
│  │  - 2-10 EC2 t3.large instances │  │
│  │  - Load Balancer (ALB)         │  │
│  │  - CPU: 2-40 vCPU (scaled)     │  │
│  │  - Memory: 8-160 GB (scaled)   │  │
│  └────────────────────────────────┘  │
│  ┌────────────────────────────────┐  │
│  │  RDS db.r6i.xlarge            │  │
│  │  - PostgreSQL 15              │  │
│  │  - 500 GB storage             │  │
│  │  - Multi-AZ: true             │  │
│  │  - Read replicas: 1-2         │  │
│  └────────────────────────────────┘  │
│  ┌────────────────────────────────┐  │
│  │  S3 (Files + Backups)          │  │
│  │  - Standard storage            │  │
│  │  - 2 TB allocation            │  │
│  │  - Versioning enabled         │  │
│  │  - Backup vault               │  │
│  └────────────────────────────────┘  │
│  ┌────────────────────────────────┐  │
│  │  CloudWatch                    │  │
│  │  - Logs, Metrics, Alarms      │  │
│  │  - 7-day retention            │  │
│  └────────────────────────────────┘  │
│  ┌────────────────────────────────┐  │
│  │  Secrets Manager               │  │
│  │  - Database credentials        │  │
│  │  - API keys / tokens           │  │
│  │  - Service account secrets     │  │
│  └────────────────────────────────┘  │
└──────────────────────────────────────┘
  Estimated cost: ~$600-1,500/month
```

### 8.3 Architectural Divergence

**Perpaxis Infrastructure Model:**
- Microservices (each service independent)
- Serverless where possible (Lambda, managed RDS)
- Auto-scaling (compute matches demand)
- Multi-region ready (via Genesis modules)
- Cost-optimized (pay for what you use)

**Frappe Infrastructure Model:**
- Monolithic application (all DocTypes in one process)
- Stateful server (session affinity required)
- Scaling is horizontal (more EC2 instances)
- Traditional database (scaling via read replicas)
- Higher ops overhead (manual updates, scaling decisions)

**Impact:**
- Frappe is not a "Genesis module" (can't be easily added/removed)
- Frappe adds infrastructure cost (~$500-1,500/month)
- Perpaxis auto-scaling doesn't apply to Frappe (manual ops)
- Multi-region Frappe requires separate deployment per region

### 8.4 Cost Analysis

**Scenario A: Frappe HRMS Only (Single Vertical)**
```
Components:
- Frappe server (EC2 t3.medium): $50/month
- RDS PostgreSQL (db.t3.micro): $30/month
- S3 storage (100 GB): $2/month
- Data transfer: $0-10/month
- Monitoring/logging: $5/month
─────────────────────────────
Total: ~$90-100/month (dev)
       ~$300-400/month (prod)
```

**Scenario B: Frappe HRMS + CRM (Single Vertical)**
```
Options:
1. Same Frappe instance (shared compute): +$50-100/month (additional storage/db)
2. Separate Frappe instances: Doubles cost (~$200-300/month prod)

Recommendation: Shared instance (same Frappe server, same database, different modules)
Total: ~$120-150/month (dev)
       ~$350-500/month (prod)
```

**Scenario C: Frappe HRMS + CRM (Multiple Verticals = 3)**
```
If shared Frappe cloud: Frappe Cloud cost × 3 verticals
If self-hosted: Same infrastructure serves all (cost stays ~$400-600/month)

Option A (Frappe Cloud): ~$150-1,500/month (3 × $50-500 each)
Option B (Self-hosted): ~$400-600/month (shared)

Recommendation: Self-hosted if more than 2 verticals
```

### 8.5 Recommendation for AWS Deployment

**For Pilot (Single Vertical, HRMS Only):**
1. Option: **Self-hosted on AWS** (more learning value)
2. Stack: EC2 + RDS + S3
3. Infrastructure-as-Code: AWS CDK (Perpaxis-native)
4. Monitoring: CloudWatch (native to AWS)
5. Cost: ~$100-120/month (dev)

**For Production (Multiple Verticals, HRMS + CRM):**
1. Option: **Self-hosted on AWS** (cost-effective at scale)
2. Stack: EC2 (auto-scaled) + RDS (Multi-AZ) + S3 + Secrets Manager
3. Separate Frappe instance per vertical (isolation + blast radius)
4. Infrastructure-as-Code: AWS CDK
5. Cost: ~$400-600/month per vertical

**Do NOT use Frappe Cloud for Perpaxis unless:**
- Operational complexity is unacceptable (team unavailable)
- Multi-region requirement (Frappe Cloud simplifies this)
- Data residency is flexible (Frappe Cloud multi-tenant shared)

---

## 9. Data Isolation & Security

### 9.1 Security Model Comparison

| Aspect | Perpaxis | Frappe | Gap |
|---|---|---|---|
| **Authentication** | JWT (Cognito) | Session (Frappe user store) | Different identity authorities |
| **Tenant Isolation** | Row-level + EF filters | Document-level + permissions | Frappe less strict |
| **Data Access Control** | (TenantId, Id) composite key | Company FK + user roles | Perpaxis stricter |
| **Encryption at Rest** | RDS managed encryption | Frappe-managed or manual | Similar capability |
| **Encryption in Transit** | HTTPS + TLS | HTTPS + TLS | Similar |
| **Audit Logging** | Application-level + EF auditing | Frappe Changelog + logs | Different mechanisms |
| **Service Account** | IAM roles (AWS) | API key (Frappe) | Different trust models |

### 9.2 Data Isolation Scenario

**Scenario: Company A (Tenant A) queries Frappe for employees**

**Without Perpaxis Bridge (Direct Frappe Access):**
```
User (email: alice@companya.com) logs into Frappe
├─ Frappe checks: Company=A set in session
├─ Query: SELECT * FROM Employee WHERE company='A'
└─ Returns: Employees from company A only

Risk: If Frappe query filter forgets company='A', all employees returned
Mitigation: Frappe's document permission engine (checks happen)
```

**With Perpaxis Bridge (BFF Layer):**
```
User (JWT with tenant_id=GUID_A) calls BFF endpoint
├─ BFF extracts tenant_id=GUID_A from JWT
├─ BFF establishes TenantScope(GUID_A)
├─ BFF looks up: GUID_A → Frappe Company 'A'
├─ BFF calls Frappe API: /api/resource/Employee?filters={"company":"A"}
├─ Frappe returns: Employees where company='A'
├─ BFF validates: All returned rows have company='A' (defense-in-depth)
├─ BFF maps to DTOs (tenant validation in code)
└─ BFF exits TenantScope

Risk: Frappe query filter failure, Frappe company mapping incorrect, BFF validation bypass
Mitigation: Perpaxis adds application-level checks + composite key validation
```

### 9.3 Recommended Security Hardening

**Layer 1: Perpaxis Application Layer**
- Validate tenant from JWT (extract tenant_id claim)
- Establish TenantScope at request entry
- Reject requests with missing/invalid tenant
- All business logic runs within scope

**Layer 2: BFF-to-Frappe Translation**
- Map TenantId → FrappeCompany at enrollment time
- Call Frappe API with company filter
- Validate all returned data includes correct company
- Log all Frappe API calls (for audit)

**Layer 3: Frappe Layer**
- Use Frappe service account with minimal permissions
- Document-level permissions (Frappe's native mechanism)
- Audit Frappe Changelog for unexpected data access

**Layer 4: Database Layer**
- RDS security groups restrict to Frappe server only
- Database-level company FK (enforced by schema)
- PostgreSQL row-level security (optional, future hardening)

**Example Code (Defense-in-Depth):**

```csharp
[HttpGet("/api/employees")]
[Authorize]
public async Task<ActionResult<List<EmployeeDto>>> GetEmployees()
{
    // Layer 1: Tenant validation
    var tenantIdClaim = User.FindFirst("tenant_id")?.Value;
    if (string.IsNullOrEmpty(tenantIdClaim)) return Forbid();
    
    var tenantId = new TenantId(tenantIdClaim);
    
    // Establish scope (enforced throughout request)
    using var scope = tenantScopeFactory.BeginScope(tenantId);
    
    // Layer 2: Tenant → Company mapping
    var company = await frappeMapper.GetFrappeCompanyAsync(tenantId);
    if (company == null) return NotFound();
    
    // Call Frappe with company filter
    var filters = new { company };
    var frappeEmployees = await frappeClient.GetAsync("Employee", filters);
    
    // Layer 3: Validate returned data
    foreach (var emp in frappeEmployees)
    {
        if (emp.Data["company"]?.ToString() != company)
        {
            logger.LogError("Frappe returned employee from wrong company");
            throw new SecurityException("Data isolation violation");
        }
    }
    
    // Layer 4: Return mapped DTOs
    var dtos = frappeEmployees.Select(e => new EmployeeDto
    {
        Id = e.Name,
        Company = e.Data["company"]?.ToString(),
        // ... mapped fields
    }).ToList();
    
    // Audit log
    auditLogger.LogDataAccess("Employee", "List", tenantId, frappeEmployees.Count);
    
    return Ok(dtos);
}
```

### 9.4 Recommendation for Data Isolation

**Implement Multi-Layer Security:**

1. **Layer 1 (Perpaxis JWT):** Every request validates tenant from JWT
2. **Layer 2 (BFF Translation):** Map tenant to Frappe company, call Frappe with filter
3. **Layer 3 (Frappe Permissions):** Frappe applies document-level permissions
4. **Layer 4 (Database):** Foreign key constraints enforce company isolation

**NOT recommended:**
- Direct database access from Angular (bypasses all layers)
- Service account with elevated permissions (violation of least privilege)
- Trusting Frappe filters alone (no Perpaxis validation)

---

## 10. Customization & Versioning

### 10.1 Frappe Customization Patterns

**Pattern 1: Custom Script (Python)**
```python
# In DocType definition
def validate(doc, method):
    if doc.salary > 1000000:
        frappe.throw("Salary cap exceeded")
```

**Problem for Perpaxis:**
- Customizations are code, stored in Frappe database (not version-controlled)
- Multiple customizations stack (order matters)
- Frappe upgrades can break custom scripts
- Testing customizations requires live Frappe instance

**Pattern 2: Custom Field**
```
Add field: "Cost Center" (Link to CostCenter)
Customize DocType Employee form
```

**Problem for Perpaxis:**
- Schema changes live in Frappe metadata (not IaC)
- Migrations are implicit (Frappe handles schema changes)
- Perpaxis requires explicit IaC for all infrastructure

**Pattern 3: Workflow State Machine**
```
Employee workflow: Draft → Submitted → Approved
Custom actions: Submit, Amend, Cancel
```

**Problem for Perpaxis:**
- Workflows are defined in Frappe UI (not code)
- Versioning is implicit (Frappe tracks changes)
- Perpaxis requires explicit workflow definitions in code

### 10.2 Versioning Impact

**Scenario: Frappe Upgrade v15 → v16**

```
Frappe v15 Release (Current)
├─ Employee DocType: 50 fields
├─ Custom scripts: 3 validations
├─ Customization metadata: Stored in DB
└─ Perpaxis BFF: Calls /api/resource/Employee

Frappe v16 Release
├─ Employee DocType: 55 fields (new fields added)
├─ Breaking change: Company field renamed to Organization
├─ Custom scripts: 1 script breaks (Company reference invalid)
├─ API response: New fields + renamed field
└─ Question: Does Perpaxis BFF break?
```

**Risk Assessment:**
- **High risk**: Custom scripts break (Frappe version pinning needed)
- **Medium risk**: API response field order changes (DTOs resilient if using string names)
- **Medium risk**: New fields in Frappe response (BFF mapping ignores unknown fields)
- **High risk**: Renamed fields (BFF queries exact field names; must track renaming)

### 10.3 Version Management Strategy

**Approach 1: Version-Pin Frappe**
```
Frappe version: v15.5.2 (exact)
├─ Custom scripts tested against v15.5.2
├─ Perpaxis BFF assumes Employee v15.5.2 schema
├─ Upgrade only when tested + BFF updated
└─ Upgrade cycle: Annual or on-demand
```

**Pros:**
- Stability (no surprise breaking changes)
- Predictable operations

**Cons:**
- Security updates delayed (if behind latest)
- Technical debt (older version = older security patches)
- Perpetual testing before upgrade

**Approach 2: Progressive Upgrade**
```
Frappe v15.5.2 (live) → Frappe v16.0 (staging)
├─ Deploy v16 to test environment
├─ Run Frappe migration (auto-schema upgrade)
├─ Run BFF integration tests
├─ Validate custom scripts work
├─ Promote to production after sign-off
```

**Pros:**
- Shorter delay between Frappe release and production upgrade
- Earlier access to Frappe bug fixes

**Cons:**
- More frequent testing cycles
- Risk of breaking changes in minor releases

### 10.4 Recommendation for Customization

**Avoid Heavy Customization; Use BFF Translation Instead:**

**Do Not:**
```csharp
// ANTI-PATTERN: Custom Frappe field + custom script
// Perpetuates Frappe-specific logic in business domain
// Breaks when Frappe upgrades
```

**Do:**
```csharp
// RECOMMENDED: Frappe for data, BFF for logic
public class EmployeeService
{
    public async Task<EmployeeDto> GetEmployeeAsync(string id)
    {
        // Call Frappe (pure data retrieval)
        var frappeEmployee = await frappeClient.GetAsync("Employee", id);
        
        // Translate to Perpaxis domain (business logic here)
        var dto = new EmployeeDto
        {
            Id = frappeEmployee.Name,
            FullName = $"{frappeEmployee.Data["first_name"]} {frappeEmployee.Data["last_name"]}",
            IsManager = await employeeRepository.IsManagerAsync(id), // BFF logic
            CostCenter = frappeEmployee.Data["cost_center"]?.ToString(),
        };
        
        return dto;
    }
}
```

**Customization Allowed in BFF (Perpaxis code):**
- Data transformation (Frappe format → Perpaxis DTO)
- Business rule validation (not in Frappe custom scripts)
- Workflow orchestration (Perpaxis state machine, not Frappe)
- Integrations (call other services, not in Frappe)

**Customization Avoided in Frappe:**
- Custom scripts (break on upgrade)
- Workflow changes (implicit versioning)
- Schema changes (use IaC instead)

### 10.5 Recommendation

**Keep Frappe Configuration Minimal; Maximize BFF Logic:**

1. **Frappe Configuration:**
   - Standard DocTypes only (Employee, Department, Leave, etc.)
   - Standard fields only (no custom fields in Frappe)
   - Basic permissions (Frappe user roles + company)
   - No custom scripts (all validation in BFF)

2. **BFF Logic:**
   - All Perpaxis-specific business rules
   - Data transformation (Frappe → Perpaxis format)
   - Validation (input + cross-entity)
   - Workflow state machine
   - Integrations

3. **Version Management:**
   - Pin Frappe version in CDK/IaC (declarative)
   - Test each Frappe upgrade in staging
   - Update BFF DTOs as schema changes
   - Document any Frappe version dependencies

---

## 11. Operational Model

### 11.1 Deployment Model

**Current Perpaxis Deployment (Forge Generated):**
```
Developer pushes to feature branch
    ↓
GitHub Actions: Build + Test
    ↓
Pull request to develop
    ↓
PR review + approve
    ↓
Merge to develop
    ↓
GitHub Actions: Deploy to AWS Lambda (dev)
    ↓
Merge to main
    ↓
GitHub Actions: Deploy to AWS Lambda (prod)
```

**Frappe Deployment (Self-Hosted on AWS):**
```
Engineer ssh to Frappe server
    ↓
git pull (or manual code upload)
    ↓
bench install-app-update (Frappe CLI)
    ↓
Migration: bench migrate (schema changes)
    ↓
Restart Frappe server (manual or systemd)
    ↓
Smoke tests (manual or scripted)
```

**Problem:**
- Perpaxis automation (GitHub Actions) vs. Frappe manual (SSH + CLI)
- Different deployment cadences (Perpaxis: hourly, Frappe: manual)
- Risk of inconsistency if multiple engineers SSH to Frappe

### 11.2 Operational Overhead

**Perpaxis Monitoring (Existing):**
- CloudWatch Logs (automatic)
- CloudWatch Metrics (automatic)
- Lambda monitoring (AWS-native)
- Alarms on error rates (pre-configured)

**Frappe Monitoring (Additional Required):**
- SSH to Frappe server (or CloudWatch Agent)
- Monitor application logs (`/home/frappe/bench/logs/frappe.log`)
- Monitor database (RDS CloudWatch metrics)
- Monitor disk space (Frappe server + S3)
- Monitor Frappe-specific health (Python process status)
- Alarms for: CPU > 80%, Memory > 85%, Disk > 90%, Error logs

**Cost of Monitoring:**
- CloudWatch Logs: ~$0.50-5/month
- Custom metrics: ~$0.10-1/month per metric
- Alarms: ~$0.10/month each

### 11.3 Operational Procedures

**Scenario: Deploy Perpaxis BFF Change**

```
1. Engineer makes code change in BFF
2. Push to feature branch
3. GitHub Actions: build + test (automatic)
4. Open PR (automatic checks)
5. Code review (manual, 1-2 hours)
6. Merge to develop
7. GitHub Actions: deploy to Lambda (automatic)
8. Wait: 2 minutes for deployment
9. Done: BFF is live in dev
```

**Time to Deploy:** ~15 minutes (mostly review time)
**Rollback:** Revert PR + merge + 2 minutes
**Risk:** Low (Lambda is stateless)

**Scenario: Deploy Frappe Customization**

```
1. Engineer makes DocType change in Frappe UI
2. OR Engineer adds custom script (also in UI)
3. Manual backup (optional, recommended)
4. Manual migration: bench migrate (runs schema changes)
5. Restart Frappe: systemctl restart frappe
6. Manual smoke test (access UI, check basic operations)
7. Done: Frappe change is live
```

**Time to Deploy:** ~30 minutes (manual steps)
**Rollback:** Manual restore from backup (1-2 hours)
**Risk:** Medium (Frappe is stateful; manual steps error-prone)

### 11.4 Cost of Operations

**Perpaxis (Existing):**
- Engineers (CI/CD setup): Already done (amortized)
- Monitoring: ~$10/month
- Logs retention: ~$5/month
- **Operational Cost:** ~$0-50/month (mostly monitoring)

**Frappe (Additional):**
- Server: ~$50-150/month (EC2 compute)
- Database: ~$30-100/month (RDS)
- Storage: ~$2-20/month (S3)
- Monitoring: ~$10-20/month (CloudWatch)
- **Operational Cost:** ~$150-300/month
- **Operational Effort:** ~10-20 hours/month (patching, troubleshooting, backups)

### 11.5 Recommendation for Operational Model

**Automate Frappe Deployment Via IaC:**

1. **Don't:** Manual SSH to Frappe server
2. **Do:** AWS CDK for Frappe infrastructure
3. **Do:** GitHub Actions for Frappe code deployments
4. **Do:** RDS automated backups + recovery testing

**Frappe Deployment Automation (AWS CDK):**

```typescript
// cdk/frappe-stack.ts
export class FrappeStack extends cdk.Stack {
    constructor(scope: Construct, id: string) {
        super(scope, id);
        
        // EC2 instance with Frappe
        const instance = new ec2.Instance(this, 'FrappeServer', {
            vpc: vpc,
            instanceType: ec2.InstanceType.of(
                ec2.InstanceClass.T3, ec2.InstanceSize.MEDIUM),
            machineImage: ec2.AmazonLinuxImage.newFromSsmParameter(...),
            blockDevices: [{
                deviceName: '/dev/xvda',
                volume: ec2.BlockDeviceVolume.ebs(100),
            }],
        });
        
        // User data script: install Frappe
        instance.addUserData(fs.readFileSync('./frappe-install.sh').toString());
        
        // RDS database
        const db = new rds.DatabaseInstance(this, 'FrappeDB', {
            engine: rds.DatabaseInstanceEngine.postgres(...),
            instanceType: ec2.InstanceType.of(...),
            allocatedStorage: 100,
            multiAz: false,
        });
        
        // S3 for files
        const filesBucket = new s3.Bucket(this, 'FrappeFiles', {
            versioned: true,
        });
    }
}
```

**Frappe Code Deployment (GitHub Actions):**

```yaml
# .github/workflows/deploy-frappe.yml
on:
  push:
    branches: [main, develop]

jobs:
  deploy:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - name: SSH to Frappe server
        env:
          SSH_PRIVATE_KEY: ${{ secrets.FRAPPE_SSH_KEY }}
        run: |
          ssh -i /tmp/frappe_key frappe@frappe-server.internal << 'EOF'
          cd /home/frappe/bench
          git pull
          bench migrate
          systemctl restart frappe
          curl http://localhost:8000/api/resource/DocType -H "Authorization: Bearer ${{ secrets.FRAPPE_TOKEN }}" | jq .
          EOF
```

---

## 12. Architectural Conflicts & Gaps

### 12.1 Core Conflicts

| Conflict | Perpaxis | Frappe | Severity | Resolution |
|---|---|---|---|---|
| **Framework Pattern** | Polyrepo + microservices | Monolithic application | HIGH | Use Frappe as backend service only (API-consumed) |
| **Multi-Tenancy** | Row-level + JWT | Document-level + sessions | HIGH | Implement identity bridge + application-level validation |
| **Identity Authority** | AWS Cognito | Frappe user store | HIGH | Service account model (see Section 5) |
| **UI Architecture** | Microfrontend (independent MFEs) | Monolithic (Frappe Desk) | HIGH | Build native Angular UI; consume Frappe via BFF API |
| **Versioning** | Declarative IaC | Implicit (Frappe metadata) | MEDIUM | Keep Frappe config minimal; use BFF for logic |
| **Deployment Automation** | Fully automated (GitHub Actions) | Manual (SSH + CLI) | MEDIUM | Automate via IaC + GitHub Actions |
| **Scaling Model** | Auto-scaling groups (serverless-first) | Horizontal scaling (more EC2) | MEDIUM | Frappe auto-scaling requires manual ops |

### 12.2 Technical Gaps

| Gap | Impact | Workaround |
|---|---|---|
| **Frappe REST API: No multi-tenant aware** | Service account sees all data; BFF must filter | Add company filter in every BFF call |
| **Frappe API: No data transfer optimization** | Frappe returns all fields; wasteful | Frappe API doesn't support field selection (community workaround: custom endpoints) |
| **Frappe API: No versioning** | Breaking changes unannounced | Pin Frappe version; test before upgrade |
| **Frappe Webhooks: No auth** | Webhook endpoints unsecured | Use API key + HMAC validation in BFF webhook handler |
| **Frappe Customizations: Version-specific** | Custom scripts break on upgrade | Avoid custom scripts; use BFF logic instead |
| **Frappe + Perpaxis identity: Separate systems** | Two user stores to manage | Identity bridge + mapping table required |

### 12.3 Operational Gaps

| Gap | Impact | Mitigation |
|---|---|---|
| **Frappe backup/recovery not AWS-native** | Requires manual procedures | Use RDS automated backups + periodic recovery testing |
| **Frappe logs not in CloudWatch** | Fragmented observability | Deploy CloudWatch Agent on Frappe EC2 |
| **Frappe scaling not automatic** | Manual intervention for load spikes | Monitor CPU/Memory; pre-scale before peak or use scaling policies |
| **Frappe + Perpaxis cost optimization** | Two separate billing streams | Cost-optimize separately (Frappe: EC2 sizing, Perpaxis: Lambda usage) |

---

## 13. Recommended Integration Approach

### 13.1 Phased Integration Strategy

**Phase 1 (Pilot): HRMS Only, BFF-Only Consumption**

**Scope:**
- Frappe HRMS (Employee, Department, Leave, Attendance)
- BFF layer (C# / ASP.NET Core) consuming Frappe API
- Native Angular UI (Material Design)
- Single vertical (Clarivolt)

**Deliverables:**
- Frappe instance (self-hosted on AWS EC2 + RDS)
- Identity bridge (TenantId ↔ FrappeCompany mapping)
- BFF endpoints: /api/employees, /api/departments, /api/leave-requests
- Angular monolith: Employee list, detail, leave request form
- Deployment: AWS CDK + GitHub Actions

**Timeline:** 8-12 weeks
**Team:** 2-3 engineers (1 BFF, 1 UI, 1 Infra/Ops)
**Budget:** $5-10K (infrastructure) + 400-600 dev hours

**Success Criteria:**
- Create, read, update leave request (CRUDA) working end-to-end
- Multi-tenant data isolation verified
- Identity bridge handles tenant mapping correctly
- Performance: Response time < 500ms on 100-user load
- Frappe + Perpaxis integration automated (IaC + GitHub Actions)

**Gate:** Pilot must succeed before Phase 2

---

**Phase 2 (Expand): Add CRM, Multi-Vertical Support**

**Scope:**
- Frappe CRM (Lead, Customer, Opportunity, Order)
- Extend BFF: /api/leads, /api/customers, /api/opportunities
- Extend Angular UI: Sales dashboard, opportunity pipeline
- 3 verticals: Clarivolt + 2 others

**Deliverables:**
- Frappe instance with CRM module enabled (same server as HRMS)
- CRM BFF endpoints integrated
- Angular MFEs for sales domain
- Multi-vertical deployment (3 × same infrastructure)

**Timeline:** 6-8 weeks (after Phase 1)
**Team:** 2-3 engineers (same team)
**Budget:** $2-3K infrastructure (additional storage) + 200-300 dev hours

**Success Criteria:**
- CRM CRUDA working end-to-end
- Cross-vertical isolation maintained
- Frappe single-instance scaling verified (supports 3 verticals)
- Performance: Response time < 500ms at 300-user load

**Gate:** Performance / scalability review before Phase 3

---

**Phase 3 (Enhance): Deep Integrations, Customizations**

**Scope:**
- Frappe workflows (approval workflows, complex state machines)
- Perpaxis Genesis integrations (messaging, notifications)
- Frappe webhooks (bi-directional sync)
- User sync (Cognito ↔ Frappe)
- Advanced customizations (cost center integration, etc.)

**Timeline:** 10-12 weeks (after Phase 2)
**Team:** 2-3 engineers
**Budget:** 300-400 dev hours

---

### 13.2 Implementation Architecture

**Reference Architecture (Phase 1):**

```
┌─────────────────────────────────────────────────────────┐
│  Clarivolt Vertical                                     │
├─────────────────────────────────────────────────────────┤
│                                                         │
│  ┌───────────────────────────────────────────────────┐  │
│  │  Angular Web App (Perpaxis UI)                    │  │
│  │  - Employee List / Detail                        │  │
│  │  - Department Hierarchy                          │  │
│  │  - Leave Request Form                            │  │
│  │  - Standalone component, Signals, Material       │  │
│  └───────────┬───────────────────────────────────────┘  │
│              │ HTTPS / JWT                              │
│  ┌───────────▼───────────────────────────────────────┐  │
│  │  BFF (Perpaxis REST API)                          │  │
│  │  - GET /api/employees (tenant-scoped)            │  │
│  │  - POST /api/leave-requests                      │  │
│  │  - PUT /api/employees/{id}                       │  │
│  │  ├─ Validate JWT + tenant                        │  │
│  │  ├─ Call Frappe API (with company context)       │  │
│  │  ├─ Map DTO + validate tenant isolation          │  │
│  │  └─ Return response                              │  │
│  └───────────┬───────────────────────────────────────┘  │
│              │ HTTP                                      │
│  ┌───────────▼───────────────────────────────────────┐  │
│  │  Frappe Instance (HRMS)                           │  │
│  │  - Employee DocType                              │  │
│  │  - Department DocType                            │  │
│  │  - Leave Request DocType                         │  │
│  │  - PostgreSQL Backend                            │  │
│  └───────────────────────────────────────────────────┘  │
│                                                         │
├─────────────────────────────────────────────────────────┤
│  AWS Infrastructure                                     │
│  - EC2 (Frappe server)                                │
│  - RDS (PostgreSQL)                                    │
│  - S3 (File storage)                                  │
│  - Secrets Manager (API tokens)                        │
│  - CloudWatch (Monitoring)                            │
│  - Lambda (BFF endpoints) or ECS (long-running)       │
│  - ALB (Load balancer)                                │
└─────────────────────────────────────────────────────────┘
```

---

### 13.3 Integration Checklist

**Identity & Security:**
- [ ] Design TenantId ↔ FrappeCompany mapping table
- [ ] Implement identity bridge (service account model)
- [ ] Store Frappe API token in Secrets Manager
- [ ] Add defense-in-depth validation (Layer 1-4 from Section 9)
- [ ] Security review: Identity bridge, data isolation, tenant switching

**BFF Development:**
- [ ] Create IFrappeClient interface (already exists in Genesis)
- [ ] Implement EmployeeService (get, list, create, update, delete)
- [ ] Implement DepartmentService
- [ ] Implement LeaveRequestService
- [ ] Add tenant validation to all endpoints
- [ ] Add error handling (404, 403, 500)
- [ ] Add logging + audit trail

**UI Development:**
- [ ] Create Angular standalone components (Material Design)
- [ ] EmployeeListComponent (table with pagination)
- [ ] EmployeeDetailComponent (read-only or editable form)
- [ ] LeaveRequestFormComponent
- [ ] DepartmentListComponent
- [ ] Add HTTP error handling + user feedback
- [ ] Add loading states / spinners

**Infrastructure:**
- [ ] AWS CDK: Frappe server (EC2 + RDS + S3)
- [ ] GitHub Actions: CI/CD for BFF + UI
- [ ] CloudWatch: Logs, metrics, alarms
- [ ] RDS automated backups + recovery testing
- [ ] SSL/TLS certificates (ALB + API)
- [ ] Security groups + network isolation

**Testing:**
- [ ] Unit tests (BFF service layer)
- [ ] Integration tests (BFF ↔ Frappe API)
- [ ] Component tests (Angular)
- [ ] E2E tests (UI ↔ BFF ↔ Frappe)
- [ ] Security tests (tenant isolation)
- [ ] Performance tests (load, latency)

**Deployment:**
- [ ] Production checklist (pre-launch)
- [ ] Runbook: Deploy, roll back, scale, monitor
- [ ] Operational procedures (backup, restore, patch Frappe)
- [ ] On-call rotation + escalation

---

## 14. Prerequisites & Dependencies

### 14.1 Prerequisites (Must Be Done First)

**Identity Foundation (Perpaxis):**
- [x] Cognito user pool created (per vertical)
- [x] Pre-token Lambda deployed (tenant claim injection)
- [x] JWT validation implemented in existing BFF services
- [x] TenantScope enforcement in Genesis Core

**Status:** Complete (Phase 0 Revised approved)

**BFF Genesis Integration:**
- [x] Genesis.Integrations.Frappe NuGet package (created)
- [x] IFrappeClient interface (defined)
- [x] Frappe API client implementation (exists)

**Status:** Partially complete (some gaps in webhook handling)

**AWS Account Setup:**
- [x] IAM role for Perpaxis services (created)
- [x] RDS Aurora / PostgreSQL enabled (available)
- [x] S3 bucket for Frappe files (can provision)
- [x] Secrets Manager configured (available)

**Status:** Complete

### 14.2 Dependencies (Blocking Issues)

**Frappe Version Compatibility:**
- Target: Frappe v15.5+ (latest stable)
- Assumption: PostgreSQL support (default: MariaDB)
- Risk: Custom scripts written for Frappe v14 may not work in v15

**AWS CDK for Infrastructure:**
- Current state: Press Infra repo uses CDK
- Dependency: CDK module library (can reuse existing patterns)
- Effort: ~40 hours to build Frappe-specific CDK stacks

**Genesis Frappe Integration:**
- Current state: IFrappeClient interface exists
- Gap: No webhook support in current implementation
- Effort: ~20 hours to add webhook handling

### 14.3 Soft Dependencies (Nice-to-Have)

**Frappe Cloud Account (Optional):**
- For comparison with self-hosted
- Not required for pilot (self-hosted simpler for learning)

**Frappe Community Support:**
- Frappe Slack / forum for integration patterns
- Community extensions (e.g., Frappe REST API field selection)

---

## 15. Risk Assessment & Mitigation

### 15.1 Risk Matrix

| Risk | Impact | Likelihood | Severity | Mitigation |
|---|---|---|---|---|
| **Identity bridge fails** | Tenant data exposed to wrong tenant | Low | Critical | Design review + security testing + penetration test |
| **Frappe API changes break BFF** | BFF endpoints fail on Frappe update | Medium | High | Pin Frappe version + automated testing + upgrade cycle |
| **Frappe performance degradation** | Slow API responses, user frustration | Medium | Medium | Load testing + CDN / caching + horizontal scaling |
| **Multi-tenant data isolation breaks** | Tenant A sees Tenant B data | Low | Critical | Defense-in-depth validation + automated tests |
| **Operational overhead exceeds expectations** | Team overwhelmed, burnout | Medium | High | Automate deployment + monitoring + runbooks |
| **Frappe customizations become unmaintainable** | Technical debt, versioning hell | High | Medium | Keep Frappe minimal + logic in BFF + no custom scripts |
| **Cost spiral (Frappe + Perpaxis) unexpectedly high** | Budget overrun | Medium | Medium | Cost modeling upfront + right-sizing instances |

### 15.2 Mitigation Strategies

**Identity Bridge (Critical Risk):**
1. Architecture review by security expert
2. Threat modeling (identity spoofing, JWT forgery, tenant switching)
3. Penetration testing (before Phase 2)
4. Automated tests: 10+ scenarios (wrong tenant, missing tenant, etc.)
5. Code review gate: Multiple reviewers required

**Frappe Version Stability:**
1. Pin version in CDK (declarative)
2. Upgrade path: Test → Stage → Prod (3+ week cycle)
3. Automated regression tests (all CRUDA operations)
4. Frappe security advisories: Auto-update patch versions only

**Performance:**
1. Load testing: 100 → 500 → 1,000 users
2. Identify bottleneck: Frappe API, database, BFF logic?
3. Optimization: Caching, query optimization, horizontal scaling
4. SLA: 95th percentile latency < 500ms

**Data Isolation:**
1. Unit tests: Tenant validation in every endpoint
2. Integration tests: Cross-tenant data access attempts (should fail)
3. Penetration testing: Attempt to access other tenant's data
4. Audit logs: All data access logged and analyzed

---

## 16. Go/No-Go Recommendations

### 16.1 Recommendation Summary

| Capability | Recommendation | Confidence | Rationale | Next Step |
|---|---|---|---|---|
| **Frappe HRMS as backend service (BFF pattern)** | CONDITIONAL GO | 65% | Can work via REST API + BFF layer. Identity bridge required. Moderate ops overhead. | Pilot phase (Phase 1) |
| **Frappe CRM as backend service (BFF pattern)** | CONDITIONAL GO | 65% | Same as HRMS. Can be added after HRMS validation. | Phase 2 (after Phase 1 success) |
| **Frappe HRMS with Angular UI integration** | NO-GO | 95% | Tight coupling to Frappe web UI breaks Perpaxis microfrontend strategy. Build native Angular instead. | Build native Angular UI |
| **Frappe CRM with Angular UI integration** | NO-GO | 95% | Same as HRMS. Frappe UI + Angular UI = impossible to reconcile. | Build native Angular UI |
| **Frappe as central "platform" for all verticals** | NO-GO | 85% | Frappe is single-purpose; Perpaxis requires multi-domain capability. Operational silos conflict with goals. | Use Frappe as one of many backend services, not central platform |
| **Multi-tenant Frappe instance (all verticals on one Frappe)** | CONDITIONAL GO | 60% | Frappe multi-tenancy via Company field works. But ops overhead increases per vertical. | Monitor cost/complexity; consider separate instances per vertical if scales poorly |

### 16.2 Final Go/No-Go Decision

**Recommended Path: CONDITIONAL GO for HRMS + CRM Integration**

**Decision:** Proceed with Phase 1 Pilot (HRMS only, single vertical)

**Conditions:**
1. Identity bridge design approved by security team
2. BFF-to-Frappe translation layer automated (not manual)
3. Infrastructure fully in IaC (AWS CDK, no manual SSH)
4. Operational automation in place (GitHub Actions, CloudWatch)
5. Performance targets met (< 500ms latency at 100-user load)
6. Data isolation validated through penetration testing
7. Phase 1 success criteria achieved (see Section 13.1)

**If Pilot Succeeds:**
- Phase 2: Add CRM module + 2 more verticals
- Phase 3: Deep integrations + user sync
- Future: Consider multi-vertical federation (if Frappe remains stable)

**If Pilot Fails (Identity Bridge, Security, or Performance Issues):**
- Pivot: Use different backend (Zoho, NetSuite, custom microservice)
- Lessons learned: Document and archive assessment

### 16.3 Recommendation for Alternative Approaches

**If Frappe Integration is Not Viable:**

**Option A: Custom Microservice**
- Build HR microservice from scratch (.NET + PostgreSQL)
- Pros: Full control, Perpaxis-native, optimal integration
- Cons: Higher initial effort (~6 weeks), no COTS features
- Decision: Use if Frappe integration fails security/performance gate

**Option B: Zoho People (SaaS HRMS)**
- API-driven HR platform (cloud-only)
- Pros: Faster deployment, less ops overhead
- Cons: Limited customization, recurring SaaS cost, no self-hosting
- Decision: Evaluate if on-premise requirement changes

**Option C: Microsoft Teams + SharePoint (Lightweight)**
- Leverage Microsoft 365 for basic HR features
- Pros: Already in use, low additional cost
- Cons: Limited HRMS functionality, not suitable for complex HR workflows
- Decision: Evaluate for simple scenarios only

**Recommendation:** Option A (Custom Microservice) if Frappe integration fails. Option B (Zoho) if SaaS is acceptable and customization is limited.

---

## 17. Next Steps

### 17.1 Immediate Actions (Weeks 1-2)

1. **Approval Gate:**
   - [ ] Security team reviews identity bridge design
   - [ ] Architecture team approves Frappe integration approach
   - [ ] Product owner confirms Phase 1 scope (HRMS only)

2. **Design Deep Dive:**
   - [ ] Document identity bridge implementation details
   - [ ] Database schema: TenantId ↔ FrappeCompany mapping
   - [ ] BFF endpoint specifications (OpenAPI / Swagger)
   - [ ] Security test plan (data isolation, tenant switching)

3. **Infrastructure Planning:**
   - [ ] AWS CDK: Frappe stack design
   - [ ] GitHub Actions: CI/CD pipeline design
   - [ ] Cost estimate: Monthly ops cost for Phase 1

4. **Frappe Setup:**
   - [ ] Provision test Frappe instance (EC2 + RDS)
   - [ ] Install HRMS module
   - [ ] Create test data (employees, departments)
   - [ ] Document setup procedures

### 17.2 Phase 1 Implementation (Weeks 3-10)

1. **Identity Bridge (Week 3-4):**
   - Implement TenantId ↔ FrappeCompany mapping
   - Frappe service account setup
   - API token storage in Secrets Manager
   - Security review + testing

2. **BFF Development (Week 5-7):**
   - EmployeeService (CRUDA)
   - DepartmentService (CRUDA)
   - LeaveRequestService (CRUDA)
   - Tenant validation + error handling
   - Integration tests

3. **UI Development (Week 5-8):**
   - Angular components (Material Design)
   - HTTP service layer (call BFF endpoints)
   - Standalone components + Signals
   - Component tests

4. **Infrastructure & Deployment (Week 8-10):**
   - AWS CDK: Frappe + RDS + S3
   - GitHub Actions: Build + test + deploy
   - CloudWatch: Logs, metrics, alarms
   - Deployment to development environment

5. **Testing & Security (Week 10-11):**
   - Load testing (100-user baseline)
   - Security testing (tenant isolation, identity)
   - Penetration testing (identity bridge)
   - Performance optimization
   - Production readiness checklist

6. **Go-Live (Week 12):**
   - Deploy to production
   - Runbook + on-call setup
   - Team training
   - Phase 1 success criteria validation

### 17.3 Decision Gate (End of Phase 1)

**Success Criteria Review:**
- [ ] CRUDA operations working end-to-end
- [ ] Multi-tenant data isolation verified
- [ ] Performance: 95th percentile latency < 500ms
- [ ] Security: Penetration test passed
- [ ] Operational: Automated deployment + monitoring working
- [ ] Cost: Under budget (< $200/month ops)

**Decision:** Approve Phase 2 (Add CRM + Multi-Vertical) or pivot to alternative

### 17.4 Key Questions to Answer

1. **Identity Bridge:**
   - Can we reliably map Cognito tenant_id to Frappe company?
   - How do we handle tenant creation / destruction?
   - What's the blast radius if mapping corrupts?

2. **Performance:**
   - What's the latency profile: Frappe API (200ms) vs. network (100ms)?
   - Can we cache employee list to reduce API calls?
   - What's the max user load before Frappe bottlenecks?

3. **Versioning:**
   - If we upgrade Frappe from v15 to v16, what breaks?
   - Can we automate Frappe upgrades (IaC + testing)?
   - How do we rollback a failed upgrade?

4. **Cost:**
   - Total cost of ownership: BFF + Frappe + Ops?
   - Is Frappe self-hosted cheaper than Frappe Cloud?
   - What's the per-vertical cost increment (Phase 2)?

5. **Alternatives:**
   - If Frappe integration fails, what's Plan B?
   - How much effort to build custom HR microservice?
   - Is there a faster time-to-market with different approach?

---

## Appendix A: Assessment Assumptions

**Frappe Version Assumed:** v15.5+ (latest stable as of Jan 2027)

**AWS Region Assumed:** us-east-1 (Perpaxis default)

**Scale Assumptions:**
- Phase 1: 50-100 Clarivolt employees
- Phase 2: 300-500 employees across 3 verticals
- Future: Potential scale to 2,000+ across 10+ verticals

**Identity Model Assumed:** AWS Cognito (Phase 0 Revised deployed)

**BFF Technology Stack Assumed:** .NET 10 + ASP.NET Core (Perpaxis standard)

**UI Technology Stack Assumed:** Angular 21 + Angular Material (Perpaxis standard)

**Infrastructure Assumed:** AWS (EC2, RDS, S3, Secrets Manager)

**NOT Assumed:**
- Frappe Cloud (analyzed self-hosted instead)
- Multi-region deployment (Phase 1 single region)
- Complex Frappe customizations (kept Frappe minimal)
- Real-time Frappe data sync (eventual consistency acceptable)

---

## Appendix B: Document History

| Version | Date | Author | Changes |
|---|---|---|---|
| 1.0 | Jan 2027 | Anand Jayaseelan | Initial assessment |

---

## Appendix C: Glossary

| Term | Definition |
|---|---|
| **BFF** | Backend for Frontend; a backend service that adapts data to a specific frontend's needs |
| **Frappe** | Open-source full-stack web framework with built-in business applications (HRMS, CRM, etc.) |
| **Frappe HRMS** | Human Resource Management System module in Frappe (employees, leave, attendance, payroll) |
| **Frappe CRM** | Customer Relationship Management module in Frappe (leads, customers, opportunities) |
| **DocType** | Frappe's document model (similar to a database table or entity type) |
| **Perpaxis** | Clarivex's internal platform for Forge, Genesis, and Canvas |
| **Forge** | Perpaxis module that generates production-ready service scaffolds |
| **Genesis** | Perpaxis module with reusable business capability integrations |
| **Canvas** | Perpaxis module with reusable Angular UI components |
| **Vertical** | A business domain with its own cloud account, GitHub org, and service namespace |
| **Tenant** | A customer or business unit within a vertical; isolated at application/database level |
| **Identity Bridge** | A translation layer between Cognito (Perpaxis auth) and Frappe (application auth) |
| **Service Account** | A technical user (Frappe user) with limited permissions for backend-to-backend integration |
| **Multi-Tenancy** | Architecture pattern supporting multiple independent customers in a shared application |

---

## Document Status

**Classification:** Internal  
**Clearance:** Pending stakeholder review  
**Recommendation Status:** CONDITIONAL GO (pending Phase 1 pilot success)  
**Next Review Date:** End of Phase 1 (Week 12)

