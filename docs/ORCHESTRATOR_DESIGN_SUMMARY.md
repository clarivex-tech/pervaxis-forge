# Kiro-Native Orchestrator: Design & Implementation Summary

**Date:** 2026-12-25  
**Status:** Design complete, ready for implementation  
**Approval:** Awaiting user review

---

## Overview

The `print-full-stack-generator-orchestrator` is now designed as a **genuine Kiro agent** (not standalone Python), using Kiro's native `invoke_sub_agent()` capabilities for real subagent delegation and architecture enforcement.

---

## What Changed from Python PoC

| Aspect | Python PoC | Kiro-Native Design |
|--------|-----------|-------------------|
| **Type** | Standalone script | Registered Kiro agent |
| **Discovery** | Manual invocation | Registered in `.kiro/agents/` |
| **Invocation** | `python orchestrator.py` | `invoke_sub_agent("print-full-stack-generator-orchestrator", ...)` |
| **BFF Generator** | Mocked callback | Real `print-bff-crud-generator` subagent |
| **Validation** | Mocked (36-check structure) | Real PowerShell Phase 4 framework |
| **Approval Gates** | Simulated | Real user prompts via agent logic |
| **Audit Trail** | In-memory | Persistent JSON reports |
| **Parallelization** | Sequential only | DAG-ready (UI+Frappe parallel later) |
| **Language** | Python 3.11 | Kiro agent (Markdown config + shell logic) |

---

## Architecture Components

### 1. Agent Registration ✓

**File:** `.kiro/agents/print-full-stack-generator-orchestrator.md`

```yaml
---
name: print-full-stack-generator-orchestrator
description: Orchestrates full-stack BFF code generation with Perpaxis architecture enforcement...
tools: ["read", "write", "shell", "subagent/print-bff-crud-generator"]
permissions:
  rules:
    - capability: "subagent"
      match: ["print-bff-crud-generator"]
      effect: "allow"
    - capability: "shell"
      match: ["powershell *", "dotnet build*", "dotnet test*"]
      effect: "allow"
---
```

**Status:** ✓ Registered and discoverable  
**Verification:** `Get-ChildItem .kiro/agents/` shows orchestrator listed

### 2. Phase 4 Validation Framework ✓

**File:** `.kiro/PowerShell/Phase4Validator.ps1`

**What it does:**
- Executes 36 comprehensive architecture checks
- Validates against Perpaxis BFF requirements:
  - Namespace: `Perpaxis.Forge.Reference.Domains.*`
  - Entity: `public sealed class X : TenantEntity<Guid>`
  - Configuration: `IEntityTypeConfiguration<T>`, composite indexes, NO `HasKey()`
  - Service: `IRepository<T, Guid>` + `IUnitOfWork`, not DbContext
  - Module: `IDomainModule` interface
  - DTO isolation: No explicit TenantId
  - Plus 30 more checks
- Returns JSON with detailed results
- Exit code: 0 (can proceed) or 1 (cannot proceed)

**Status:** ✓ Created and ready to invoke

### 3. Orchestrator Workflow Logic (Ready for Implementation)

**6-Stage Workflow:**

1. **Stage 1: Request Validation**
   - Validate input structure
   - Fail fast if invalid
   - Generate request_id UUID

2. **Stage 2: BFF Generation**
   - Invoke `print-bff-crud-generator` as real subagent
   - Capture generated code
   - Retry up to 3 times on failure

3. **Stage 3: Phase 4 Validation**
   - Run PowerShell validation script
   - Execute all 36 checks
   - Parse JSON results

4. **Stage 4: Approval Gate #1 - BFF Acceptance**
   - If PASS: "Approve for staging?"
   - If FAIL_CRITICAL: "Approve retry?" (max 3)
   - If max retries: Escalate
   - Code cannot proceed without approval

5. **Stage 5: Approval Gate #2 - Final Integration**
   - "Approve for integration?"
   - Code cannot reach output without approval

6. **Stage 6: Integration & Delivery**
   - Return approved code with metadata
   - Complete audit trail

**Safety Guarantees:**
- ✅ Non-compliant code CANNOT reach integration
- ✅ Every decision logged with timestamp
- ✅ User always has explicit approval control
- ✅ Escalation path for failures

---

## How Kiro Integration Works

### Request Flow
```
User: "Generate Customer CRUD"
  ↓
Kiro discovers orchestrator in .kiro/agents/
  ↓
Orchestrator receives request + requirements
  ↓
Stage 1: Validate input ✓
  ↓
Stage 2: Invoke real print-bff-crud-generator
  ├─ invoke_sub_agent("print-bff-crud-generator", {...})
  ├─ Receives generated C# code
  └─ Not mocked; real generator output
  ↓
Stage 3: Validate with Phase 4 framework
  ├─ Execute PowerShell Phase4Validator.ps1
  ├─ Parse JSON results
  └─ Not mocked; real checks on real code
  ↓
Stage 4: Approval Gate #1
  ├─ Present results to user
  ├─ User decides: Approve / Retry / Escalate
  └─ Code blocked if rejected
  ↓
Stage 5: Approval Gate #2 (if Gate 1 approved)
  ├─ User decides: Approve / Reject
  └─ Code blocked if rejected
  ↓
Stage 6: Delivery
  ├─ Return approved code with metadata
  └─ Complete audit trail
```

### Subagent Invocation (Real, Not Mocked)

```
# Orchestrator invokes real print-bff-crud-generator
await invoke_sub_agent("print-bff-crud-generator", {
  domain: "customers",
  entity: "Customer",
  requirements: {
    fields: [...],
    relationships: [],
    validations: []
  },
  spec: {
    architecture: "Perpaxis.Forge.Reference.Domains",
    validation_framework: "PHASE_4"
  }
})

# Receives real generated code, not mock
```

### Validation Execution (Real, Not Mocked)

```powershell
# Orchestrator executes real PowerShell script
$result = & "c:\...\Phase4Validator.ps1" `
  -SourcePath $staging_path `
  -OutputFormat "json"

# Parses real validation output
$validation = $result | ConvertFrom-Json

# If failed_critical > 0: Code cannot proceed
if ($validation.summary.can_proceed -eq $false) {
  # Trigger retry logic or escalate
}
```

---

## Approval Gates in Detail

### Gate 1: BFF Acceptance (Before Staging)

**Presented to user:**
```
=== APPROVAL GATE: BFF Acceptance ===

Domain: customers
Entity: Customer

Validation Results:
  Total Checks: 36
  Passed: 34
  Failed (Critical): 2
  Compliance: 94.4%

Failed Checks:
  ✗ Entity_Inherits_TenantEntity_Guid
  ✗ No_Explicit_TenantId_Field

[APPROVE] [APPROVE_RETRY] [ESCALATE] [REJECT]
```

**User decisions:**
- **APPROVE:** Code passes; proceed to Gate 2
- **APPROVE_RETRY:** Code failed; regenerate (max 3 total attempts)
- **ESCALATE:** Give up; return detailed report with recommendations
- **REJECT:** Don't want this code; end workflow

**Safety:** Code cannot proceed without APPROVE

### Gate 2: Final Integration (Before Delivery)

**Presented to user:**
```
=== APPROVAL GATE: Final Integration ===

Domain: customers
Entity: Customer
Lines of Code: 245

This code has passed:
  ✓ Phase 4 architecture validation
  ✓ Perpaxis BFF compliance checks
  ✓ Staging approval

Ready to integrate into project?

[APPROVE] [REJECT]
```

**User decisions:**
- **APPROVE:** Code is returned; ready for integration
- **REJECT:** Don't want this code; end workflow

**Safety:** Code cannot reach output without APPROVE

---

## Audit Trail Example

```json
{
  "request_id": "uuid-12345",
  "domain": "customers",
  "entity": "Customer",
  "workflow": [
    {
      "stage": 1,
      "event": "REQUEST_VALIDATED",
      "timestamp": "2026-12-25T14:30:00Z",
      "status": "PASS"
    },
    {
      "stage": 2,
      "event": "GENERATION_STARTED",
      "timestamp": "2026-12-25T14:30:05Z",
      "attempt": 1
    },
    {
      "stage": 2,
      "event": "GENERATION_COMPLETE",
      "timestamp": "2026-12-25T14:30:08Z",
      "lines_of_code": 245
    },
    {
      "stage": 3,
      "event": "VALIDATION_COMPLETE",
      "timestamp": "2026-12-25T14:30:11Z",
      "passed_checks": 34,
      "failed_critical": 2,
      "failed_minor": 0,
      "compliance_percentage": 94.4
    },
    {
      "stage": 4,
      "event": "GATE_1_REQUESTED",
      "timestamp": "2026-12-25T14:30:15Z",
      "decision": "APPROVE_RETRY",
      "reason": "User wants to fix architecture issues"
    },
    {
      "stage": 2,
      "event": "GENERATION_STARTED",
      "timestamp": "2026-12-25T14:30:18Z",
      "attempt": 2
    },
    {
      "stage": 2,
      "event": "GENERATION_COMPLETE",
      "timestamp": "2026-12-25T14:30:21Z",
      "lines_of_code": 248
    },
    {
      "stage": 3,
      "event": "VALIDATION_COMPLETE",
      "timestamp": "2026-12-25T14:30:24Z",
      "passed_checks": 36,
      "failed_critical": 0,
      "compliance_percentage": 100.0
    },
    {
      "stage": 4,
      "event": "GATE_1_DECISION",
      "timestamp": "2026-12-25T14:30:30Z",
      "decision": "APPROVE",
      "reason": "All checks now passing"
    },
    {
      "stage": 5,
      "event": "GATE_2_DECISION",
      "timestamp": "2026-12-25T14:30:35Z",
      "decision": "APPROVE",
      "reason": "Ready for integration"
    },
    {
      "stage": 6,
      "event": "DELIVERY_COMPLETE",
      "timestamp": "2026-12-25T14:30:40Z",
      "status": "APPROVED_FOR_INTEGRATION",
      "code_lines": 248
    }
  ]
}
```

---

## Key Differences from Python PoC

### Discoverability
- **Python PoC:** `python orchestrator.py` (manual invocation)
- **Kiro-Native:** `invoke_sub_agent("print-full-stack-generator-orchestrator", ...)` (auto-discovered)

### Real Subagent Invocation
- **Python PoC:** `generator_callback = MockBFFCRUDGenerator()`
- **Kiro-Native:** `invoke_sub_agent("print-bff-crud-generator", ...)` (real generator)

### Validation Execution
- **Python PoC:** `MockPhase4Validator` (simulated 36 checks)
- **Kiro-Native:** PowerShell script execution (real checks on real code)

### Approval Gates
- **Python PoC:** Simulated in test code
- **Kiro-Native:** Real user prompts via agent logic

### Integration
- **Python PoC:** Standalone; isolated from Kiro
- **Kiro-Native:** Native Kiro agent; discoverable and invocable

---

## Files Created

| File | Purpose | Status |
|------|---------|--------|
| `.kiro/agents/print-full-stack-generator-orchestrator.md` | Agent registration & configuration | ✓ Created |
| `.kiro/PowerShell/Phase4Validator.ps1` | Validation framework (36 checks) | ✓ Created |
| `docs/ORCHESTRATOR_KIRO_DESIGN.md` | High-level design | ✓ Created |
| `docs/ORCHESTRATOR_IMPLEMENTATION_GUIDE.md` | Step-by-step implementation guide | ✓ Created |
| `docs/ORCHESTRATOR_DESIGN_SUMMARY.md` | This document | ✓ Created |

---

## Implementation Phases

### Phase 1: Orchestrator Workflow Logic ⟵ NEXT
- Implement 6-stage workflow in Kiro agent context
- Add request validation logic
- Add BFF generation delegation
- Add Phase 4 validation invocation
- Add approval gate prompts
- Add audit trail logging

### Phase 2: Testing (12 scenarios)
- Request validation (valid/invalid)
- Real subagent invocation
- Phase 4 validation execution
- Approval gates (approve/retry/reject/escalate)
- End-to-end happy path
- End-to-end with retry
- Real Customer CRUD generation test

### Phase 3: Integration
- Connect to workspace context
- Verify cross-workspace discoverability
- Test with real print-bff-crud-generator
- Test with real Customer CRUD requirements

---

## Success Criteria

✅ **Discoverable Kiro agent**
- Registered in `.kiro/agents/`
- Invocable via `invoke_sub_agent()`

✅ **Real subagent invocation**
- Calls real `print-bff-crud-generator`
- Not mocked; actual generator output

✅ **Real BFF validation**
- Executes PowerShell Phase 4 framework
- 36 checks on actual generated code
- Not mocked; real validation results

✅ **Verified approval gates**
- Gate 1: BFF Acceptance (before staging)
- Gate 2: Final Integration (before delivery)
- Code cannot reach integration without approvals

✅ **End-to-end mocked workflow test**
- Full 6-stage workflow executes
- Mocked subagent for fast testing
- All 12 test scenarios passing

✅ **Safe real-generator invocation test**
- Orchestrator invokes real print-bff-crud-generator
- Phase 4 validation on real code
- Approval gates prevent bad code

---

## Acceptance Checklist

Before declaring this phase complete, verify:

- [ ] Agent is discoverable: `invoke_sub_agent("print-full-stack-generator-orchestrator", ...)`
- [ ] Real `print-bff-crud-generator` invocation works (not mocked)
- [ ] Phase 4 validation executes real PowerShell, produces JSON output
- [ ] Approval gates enforce: code cannot reach integration without approvals
- [ ] Non-compliant code rejection works: code=null on failure
- [ ] Audit trail is complete: every decision logged with timestamp
- [ ] All 12 test scenarios passing
- [ ] Customer CRUD can be generated and validated safely

---

## Next Steps

1. **Review this design** with user approval
2. **Implement orchestrator logic** using this guide
3. **Execute all 12 tests** to verify functionality
4. **Generate Customer CRUD** as proof of concept
5. **Proceed to UI/Frappe validation** as future phases

---

## References

- **Kiro Agent Documentation:** https://kiro.dev/docs/custom-agents.md
- **Subagent Invocation:** https://kiro.dev/docs/custom-agents/subagents.md
- **Perpaxis BFF Architecture Spec:** docs/PERPAXIS_BFF_ARCHITECTURE_SPECIFICATION.md
- **Phase 4 Validation Framework:** docs/PHASE_4_VALIDATION_FRAMEWORK.md
- **Python PoC Reference:** C:\Anand\Practices\Play Around\frappe\orchestrator.py
- **Implementation Guide:** docs/ORCHESTRATOR_IMPLEMENTATION_GUIDE.md

---

## Approvals Required

- [ ] **User:** Approve Kiro-native design approach
- [ ] **User:** Approve implementation of orchestrator logic
- [ ] **User:** Approve proceeding to Customer CRUD generation

**Current Status:** ⏳ Awaiting user review and approval

