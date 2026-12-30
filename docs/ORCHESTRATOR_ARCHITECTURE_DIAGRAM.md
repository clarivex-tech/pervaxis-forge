# Orchestrator Architecture: Visual Diagrams

---

## 1. System Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        Kiro IDE / CLI                           │
└──────────────────────────────┬──────────────────────────────────┘
                               │
                               ▼
┌─────────────────────────────────────────────────────────────────┐
│          invoke_sub_agent("print-full-stack-...")               │
│                                                                 │
│  ┌─────────────────────────────────────────────────────────┐   │
│  │  .kiro/agents/                                          │   │
│  │  print-full-stack-generator-orchestrator.md             │   │
│  │  - Kiro agent (registered & discoverable)              │   │
│  │  - Tools: read, write, shell                           │   │
│  │  - Subagent: print-bff-crud-generator                  │   │
│  │  - Permissions: Configured for real invocation         │   │
│  └──────────────────────────┬──────────────────────────────┘   │
│                             │                                   │
│  ┌──────────────────────────▼──────────────────────────────┐   │
│  │                  ORCHESTRATOR LOGIC                      │   │
│  │  (6-Stage Workflow)                                     │   │
│  │                                                         │   │
│  │  Stage 1: Request Validation                           │   │
│  │  Stage 2: BFF Generation (real subagent)              │   │
│  │  Stage 3: Phase 4 Validation (PowerShell)             │   │
│  │  Stage 4: Approval Gate #1 (BFF Acceptance)           │   │
│  │  Stage 5: Approval Gate #2 (Final Integration)         │   │
│  │  Stage 6: Delivery (approved code)                     │   │
│  └──────────────────────────┬──────────────────────────────┘   │
│                             │                                   │
│  ┌──────────────────────────┴──────────────────────────────┐   │
│  │            Component Integration Points                 │   │
│  │                                                         │   │
│  │  ├─ print-bff-crud-generator (real subagent)           │   │
│  │  ├─ Phase4Validator.ps1 (PowerShell validation)        │   │
│  │  ├─ Perpaxis architecture spec (enforcement)           │   │
│  │  └─ User approval prompts (gates)                      │   │
│  └─────────────────────────────────────────────────────────┘   │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
```

---

## 2. 6-Stage Workflow

```
START
  │
  ▼
┌──────────────────────────────────────┐
│  Stage 1: Request Validation         │
│  ├─ Validate domain/entity           │
│  ├─ Validate fields/requirements     │
│  └─ Generate request_id UUID         │
└──────────────────────┬───────────────┘
                       │
                 YES ◄─┴─► NO ─→ Return VALIDATION_FAILED
                       │
                       ▼
┌──────────────────────────────────────┐
│  Stage 2: BFF Generation             │
│  ├─ invoke_sub_agent()               │ ◄─── REAL (not mocked)
│  ├─ Receive generated code           │
│  ├─ Retry on failure (max 3)         │
│  └─ Store in staging area            │
└──────────────────────┬───────────────┘
                       │
              Success ◄┴─► Fail (attempt < 3) ─→ RETRY
                       │        (escalate if attempt >= 3)
                       │
                       ▼
┌──────────────────────────────────────┐
│  Stage 3: Phase 4 Validation         │
│  ├─ Execute PowerShell script        │ ◄─── REAL (not mocked)
│  ├─ Run 36 architecture checks       │
│  ├─ Parse JSON validation results    │
│  └─ Determine: PASS / FAIL_CRITICAL  │
└──────────────────────┬───────────────┘
                       │
                       ▼
┌──────────────────────────────────────────────────────┐
│  Stage 4: Approval Gate #1 (BFF Acceptance)         │
│                                                      │
│  If PASS:                If FAIL_CRITICAL:          │
│  ├─ Prompt: Approve?    ├─ Prompt: Retry?          │
│  └─ Next: Stage 5       ├─ If attempt < 3: Stage 2 │
│                         ├─ If attempt >= 3: Escalate│
│                         └─ Escalate: Return report  │
│                                                      │
│  User Decisions:                                     │
│  ├─ APPROVE → Gate 1 Approved ─→ Stage 5           │
│  ├─ APPROVE_RETRY → Return to Stage 2 (retry)     │
│  ├─ ESCALATE → Return escalation report (code=null)│
│  └─ REJECT → Return rejected (code=null)           │
└──────────────────────┬───────────────────────────────┘
                       │
                 Gate 1 Approved
                       │
                       ▼
┌──────────────────────────────────────────────┐
│  Stage 5: Approval Gate #2 (Final Integration)
│  ├─ Prompt: Approve for integration?         │
│  └─ User Decisions:                          │
│     ├─ APPROVE → Stage 6 (Delivery)         │
│     └─ REJECT → Return rejected (code=null) │
└──────────────────────┬──────────────────────┘
                       │
                 Gate 2 Approved
                       │
                       ▼
┌──────────────────────────────────────┐
│  Stage 6: Delivery                   │
│  ├─ Return approved code             │
│  ├─ Return metadata                  │
│  ├─ Return validation results        │
│  ├─ Return approval decisions        │
│  ├─ Return complete audit trail      │
│  └─ Exit: APPROVED_FOR_INTEGRATION   │
└──────────────────────┬───────────────┘
                       │
                       ▼
                      END
```

---

## 3. Data Flow: Request to Approval

```
┌────────────────────┐
│  User Request      │
│  - domain          │
│  - entity          │
│  - requirements    │
└────────┬───────────┘
         │
         ▼
┌──────────────────────────┐
│  Stage 1 Validation      │
│  Fail? → VALIDATION_FAIL │
└────────┬─────────────────┘
         │
         ▼
┌──────────────────────────┐
│  Stage 2 Generation      │
│  invoke_sub_agent()      │◄── Calls real print-bff-crud-generator
│  Generated Code          │
└────────┬─────────────────┘
         │
         ▼
┌──────────────────────────┐
│  Stage 3 Validation      │
│  Phase4Validator.ps1     │◄── Executes real PowerShell
│  36 Checks → JSON        │
└────────┬─────────────────┘
         │
         ├─ failed_critical == 0?
         │  YES ↓           NO ↓
         │  PASS         FAIL_CRITICAL
         │  ↓            ↓
         ├──────────────────────────┐
         ▼                          ▼
    ┌────────┐                 ┌────────────┐
    │ APPROVE│                 │ APPROVE    │
    │ for    │                 │ RETRY      │
    │staging?│                 │ (max 3)?   │
    └────┬───┘                 └─────┬──────┘
         │                           │
   YES ◄─┴─► NO                     │
   GATE 1   REJECT           YES ◄──┴─► NO
   APPROVED (code=null)      RETRY  ESCALATE
     │                       (Stage 2) (Report)
     ▼
┌──────────────────────────┐
│ Gate 2 Final Integration │
│ Approve for integration? │
└────┬───────────────────┬─┘
     │                   │
  YES                   NO
APPROVE                REJECT
(code=null)
     │
     ▼
  DELIVERY
  (code returned)
```

---

## 4. Approval Gates in Detail

```
╔════════════════════════════════════════════════════════════════╗
║           APPROVAL GATE #1: BFF ACCEPTANCE                    ║
║           (Before Staging)                                    ║
╠════════════════════════════════════════════════════════════════╣
║                                                                ║
║  Validation Results:                                           ║
║  ┌──────────────────────────────────────────────────────────┐ ║
║  │ Domain: customers                                        │ ║
║  │ Entity: Customer                                         │ ║
║  │                                                          │ ║
║  │ Checks Passed:   34/36                                   │ ║
║  │ Checks Failed:   2 (Critical)                            │ ║
║  │ Compliance:      94.4%                                   │ ║
║  │                                                          │ ║
║  │ Failed Checks:                                           │ ║
║  │  ✗ Entity_Inherits_TenantEntity_Guid                     │ ║
║  │  ✗ No_Explicit_TenantId_Field                            │ ║
║  └──────────────────────────────────────────────────────────┘ ║
║                                                                ║
║  User Decision:                                                ║
║  ┌──────────────────────────────────────────────────────────┐ ║
║  │ [APPROVE]  → Gate 1 Approved, proceed to Gate 2         │ ║
║  │ [RETRY]    → Return to Generation (attempt 2/3)         │ ║
║  │ [ESCALATE] → Return report with recommendations         │ ║
║  │ [REJECT]   → Return rejected, code=null                 │ ║
║  └──────────────────────────────────────────────────────────┘ ║
║                                                                ║
╚════════════════════════════════════════════════════════════════╝
                              │
                              ▼
╔════════════════════════════════════════════════════════════════╗
║           APPROVAL GATE #2: FINAL INTEGRATION                 ║
║           (Before Delivery)                                   ║
╠════════════════════════════════════════════════════════════════╣
║                                                                ║
║  Code Summary:                                                 ║
║  ┌──────────────────────────────────────────────────────────┐ ║
║  │ Domain: customers                                        │ ║
║  │ Entity: Customer                                         │ ║
║  │ Lines of Code: 248                                       │ ║
║  │ Namespace: Perpaxis.Forge.Reference.Domains.Customers  │ ║
║  │                                                          │ ║
║  │ ✓ Phase 4 architecture validation: PASSED               │ ║
║  │ ✓ Perpaxis BFF compliance checks: PASSED                │ ║
║  │ ✓ Staging approval: GRANTED                             │ ║
║  └──────────────────────────────────────────────────────────┘ ║
║                                                                ║
║  User Decision:                                                ║
║  ┌──────────────────────────────────────────────────────────┐ ║
║  │ [APPROVE] → Code returned, ready for integration        │ ║
║  │ [REJECT]  → Return rejected, code=null                  │ ║
║  └──────────────────────────────────────────────────────────┘ ║
║                                                                ║
╚════════════════════════════════════════════════════════════════╝
                              │
                              ▼
                         DELIVERY
                       (code returned)
```

---

## 5. Component Interaction

```
┌─────────────────────────────────────────────────────────────────┐
│                     ORCHESTRATOR AGENT                          │
│  .kiro/agents/print-full-stack-generator-orchestrator.md        │
├─────────────────────────────────────────────────────────────────┤
│                                                                 │
│  ┌────────────────────────────────────────────────────────┐    │
│  │  Stage 1: Request Validation                           │    │
│  │  - Validate input structure                            │    │
│  │  - Generate request_id                                 │    │
│  └────────────────────────────────────────────────────────┘    │
│                                                                 │
│  ┌────────────────────────────────────────────────────────┐    │
│  │  Stage 2: BFF Generation                               │    │
│  │  - Invoke: print-bff-crud-generator (REAL subagent)   │    │
│  │  - Return: Generated C# code                           │    │
│  │  - Staging: Store in temporary location                │    │
│  └────────────────────────────────────────────────────────┘    │
│                                                                 │
│  ┌────────────────────────────────────────────────────────┐    │
│  │  Stage 3: Phase 4 Validation                           │    │
│  │  - Execute: .kiro/PowerShell/Phase4Validator.ps1       │    │
│  │  - Return: JSON with 36 checks                         │    │
│  │  - Parse: Results into decision objects                │    │
│  └────────────────────────────────────────────────────────┘    │
│                                                                 │
│  ┌────────────────────────────────────────────────────────┐    │
│  │  Stage 4-5: Approval Gates                             │    │
│  │  - Gate 1: BFF Acceptance (before staging)            │    │
│  │  - Gate 2: Final Integration (before delivery)         │    │
│  │  - Decision: APPROVE / REJECT / RETRY / ESCALATE       │    │
│  └────────────────────────────────────────────────────────┘    │
│                                                                 │
│  ┌────────────────────────────────────────────────────────┐    │
│  │  Stage 6: Delivery                                     │    │
│  │  - Return: Code + metadata + audit trail              │    │
│  │  - Status: APPROVED_FOR_INTEGRATION                    │    │
│  └────────────────────────────────────────────────────────┘    │
│                                                                 │
│  ┌────────────────────────────────────────────────────────┐    │
│  │  Audit Trail                                           │    │
│  │  - Every stage: timestamp + event + result             │    │
│  │  - Every gate: timestamp + decision + reason           │    │
│  │  - Every retry: attempt # / max 3                      │    │
│  └────────────────────────────────────────────────────────┘    │
│                                                                 │
└─────────────────────────────────────────────────────────────────┘
         ▲                                              │
         │                                              ▼
    ┌────┴─────────────────────────────────────────┐─────────┐
    │                                              │         │
┌───┴──────────────────┐              ┌─────────────┴───┐  ┌──┴──────────┐
│  print-bff-crud-     │              │  Phase4Validator│  │   User      │
│  generator (real     │              │  .ps1 (real     │  │  Approval   │
│  subagent)           │              │  PowerShell)    │  │  Decisions  │
├──────────────────────┤              ├─────────────────┤  ├─────────────┤
│ Generates code for:  │              │ Validates:      │  │ Gate 1:     │
│ - Entity class       │              │ - Namespace     │  │ ├─ Approve  │
│ - Configuration      │              │ - Entity inher. │  │ ├─ Retry    │
│ - Service            │              │ - Config pattern│  │ ├─ Escalate │
│ - Module             │              │ - Service inj.  │  │ └─ Reject   │
│ - DTOs               │              │ - Module impl.  │  │             │
│                      │              │ - Plus 30 more  │  │ Gate 2:     │
│ Returns: C# code     │              │                 │  │ ├─ Approve  │
│          Metadata    │              │ Returns: JSON   │  │ └─ Reject   │
│                      │              │          Exit 0 │  │             │
│                      │              │          or 1   │  │             │
└──────────────────────┘              └─────────────────┘  └─────────────┘
```

---

## 6. Future Extension Points

```
┌────────────────────────────────────────────────────────────────────┐
│                   ORCHESTRATOR (CURRENT)                           │
│  Stage 3: BFF Validation (PowerShell)                              │
└────────────────────────┬───────────────────────────────────────────┘
                         │
        ┌────────────────┼────────────────┐
        │                │                │
        ▼                ▼                ▼
┌──────────────┐  ┌──────────────┐  ┌──────────────┐
│  BFF         │  │  UI          │  │  Frappe      │
│  Validation  │  │  Validation  │  │  Validation  │
│  (CURRENT)   │  │  (FUTURE)    │  │  (FUTURE)    │
│              │  │              │  │              │
│ PowerShell   │  │ TypeScript   │  │ Python       │
│ 36 checks    │  │ ESLint + NG  │  │ frappe.py    │
│              │  │ Material     │  │ permissions  │
└──────┬───────┘  └──────┬───────┘  └──────┬───────┘
       │                 │                 │
       └─────────────────┼─────────────────┘
                         │
              (Parallel DAG execution)
                         │
        ┌────────────────┴────────────────┐
        │                                 │
        ▼                                 ▼
   Combine Results              Determine: Can Proceed?
        │
        ▼
   Gate 1: BFF Acceptance
   (considers all 3 validators)
```

---

## 7. Error Handling Flow

```
┌─────────────────────────┐
│  Generation Fails       │
│  or Validation Fails    │
└────────────┬────────────┘
             │
             ▼
        ┌────────────┐
        │ Attempt #? │
        └┬───┬───┬───┘
         │   │   │
    1    │   │   │  3
    ▼    │   │   ▼
  RETRY  │   │ ESCALATE
         │   │   │
         │   │ 2 │
         │   ▼ │
         │ RETRY
         │   │
         │   ▼
         └─→ ESCALATE

ESCALATE:
  Return {
    status: "ESCALATED",
    reason: "Failed validation after 3 attempts",
    failures: [attempt 1, attempt 2, attempt 3],
    recommendations: [...],
    code: null
  }
```

---

## 8. Safety Guarantees

```
┌─────────────────────────────────────────────────────────────┐
│                    SAFETY GUARANTEES                        │
├─────────────────────────────────────────────────────────────┤
│                                                             │
│  1. Non-compliant code CANNOT reach integration            │
│     ├─ Gate 1 must APPROVE                                 │
│     ├─ Gate 2 must APPROVE                                 │
│     └─ Both gates are explicit user decisions             │
│                                                             │
│  2. Every decision is logged                              │
│     ├─ Timestamp                                           │
│     ├─ User decision                                       │
│     ├─ Reason (if provided)                               │
│     └─ Complete audit trail                               │
│                                                             │
│  3. User always has control                               │
│     ├─ APPROVE at each gate                               │
│     ├─ REJECT at any gate (code=null)                     │
│     ├─ RETRY up to 3 times                                │
│     └─ ESCALATE if unsure                                 │
│                                                             │
│  4. Code is null on any failure path                      │
│     ├─ Validation FAIL → code=null (until retry approved) │
│     ├─ Gate 1 REJECT → code=null                          │
│     ├─ Gate 2 REJECT → code=null                          │
│     └─ ESCALATE → code=null                               │
│                                                             │
│  5. Max retries enforced                                  │
│     ├─ Max 3 generation attempts                          │
│     ├─ Each attempt must pass validation                  │
│     ├─ User approves each retry                           │
│     └─ Automatic escalation after 3                       │
│                                                             │
└─────────────────────────────────────────────────────────────┘
```

---

## Summary

The orchestrator architecture ensures:

✅ **Real integration** — Kiro agent, not standalone script  
✅ **Real code generation** — `print-bff-crud-generator` invoked as real subagent  
✅ **Real validation** — PowerShell Phase 4 framework, 36 checks  
✅ **Safety gates** — 2 approval gates prevent bad code  
✅ **Auditability** — Complete decision trail for compliance  
✅ **User control** — Explicit approvals at each gate  
✅ **Extensibility** — UI/Frappe validation ready as parallel validators  

