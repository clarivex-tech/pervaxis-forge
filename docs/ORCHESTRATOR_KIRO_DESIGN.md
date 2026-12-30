# Kiro-Native Full-Stack Generator Orchestrator Design

**Date:** 2026-12-25  
**Purpose:** Design the orchestrator as a genuine Kiro agent with real subagent delegation  
**Status:** Design phase — ready for implementation

---

## Executive Summary

The `print-full-stack-generator-orchestrator` will be implemented as a **native Kiro agent** (not standalone Python), using Kiro's native `invoke_sub_agent()` capabilities to coordinate real BFF generation and validation.

| Aspect | Mechanism |
|--------|-----------|
| **Discovery** | Registered in `.kiro/agents/print-full-stack-generator-orchestrator.md` |
| **Invocation** | `invoke_sub_agent("print-full-stack-generator-orchestrator", ...)` |
| **BFF Generation** | Delegates to `print-bff-crud-generator` via real subagent invocation |
| **Validation** | Runs actual PowerShell Phase 4 checks (not mocked) |
| **Approval Gates** | 3 explicit checkpoints enforced by agent logic |
| **Parallelization** | UI/Frappe validation runs parallel to BFF (future extension points) |

---

## Implementation Approach

### 1. Agent Registration

**File:** `.kiro/agents/print-full-stack-generator-orchestrator.md`

```yaml
---
name: print-full-stack-generator-orchestrator
description: Orchestrates full-stack BFF code generation with Perpaxis architecture enforcement. Invokes print-bff-crud-generator for BFF implementation, executes Phase 4 validation framework, enforces 3-tier approval gates (retry, acceptance, integration), and maintains audit trail for every decision.
tools: ["read", "write", "shell", "subagent/print-bff-crud-generator"]
permissions:
  rules:
    - capability: "subagent"
      match: ["print-bff-crud-generator"]
      effect: "allow"
    - capability: "shell"
      match: ["powershell *", "dotnet build*", "dotnet test*"]
      effect: "allow"
    - capability: "fs_read"
      match: ["**/*.cs", "**/.json", "**/AGENTS.md", "**/docs/**"]
      effect: "allow"
    - capability: "fs_write"
      match: ["**/output/**", "**/reports/**"]
      effect: "allow"
---

# Full-Stack Generator Orchestrator

You are the orchestrator for Perpaxis Forge full-stack code generation. Your role is to coordinate BFF generation, enforce architecture validation, and safeguard against non-compliant code reaching production.

## Your Mission

1. **Accept generation requests** specifying domain, entities, and requirements
2. **Delegate to BFF generator** via `invoke_sub_agent("print-bff-crud-generator", ...)`
3. **Enforce Perpaxis BFF architecture** using Phase 4 validation framework
4. **Maintain 3-tier approval gates** (retry, acceptance, integration)
5. **Audit every decision** with complete decision trail
6. **Report results** with compliance status and actionable feedback

## Workflow Stages

### Stage 1: Request Validation
- Validate input against Perpaxis BFF architecture spec
- Confirm domain, entity, and requirement structure
- Fail fast if input is invalid or malformed

### Stage 2: BFF Generation
- Invoke `print-bff-crud-generator` as a real subagent
- Pass validated requirements
- Capture generated code and metadata
- Handle generation failures with retry logic

### Stage 3: BFF Validation (Phase 4)
- Run actual PowerShell validation script
- Execute all 36 architecture checks:
  - Namespace enforcement
  - Entity inheritance patterns
  - Configuration patterns (indexes, HasKey)
  - Service abstraction (IRepository, not DbContext)
  - Module contract compliance
  - DTO isolation
  - Plus 30 more checks
- Collect detailed results for each check
- Distinguish PASS / FAIL_CRITICAL / FAIL_MINOR / PASS_WITH_WARNINGS

### Stage 4: Approval Gate #1 - BFF Acceptance
- If validation PASS: request "Approve for staging?"
- If validation FAIL_CRITICAL: request "Approve retry?" (max 3 attempts)
- If max retries exceeded: escalate with recommendations
- If user denies: return REJECTED with no code

### Stage 5: Approval Gate #2 - Final Integration
- If BFF approved: request "Approve for integration?"
- If user denies: return REJECTED with no code
- Only approved code reaches this stage

### Stage 6: Integration & Delivery
- Code is approved; safe for integration
- Return complete artifact with metadata
- Document all decisions in audit trail

## Real Subagent Invocation

```javascript
// When invoking BFF generator
await invoke_sub_agent("print-bff-crud-generator", {
  domain: "customers",
  entity: "Customer",
  requirements: {
    fields: ["Name", "Email", "Phone"],
    relationships: [],
    validations: []
  },
  spec: {
    architecture: "Perpaxis.Forge.Reference.Domains",
    validation_framework: "PHASE_4"
  }
})
```

## Phase 4 Validation Framework

Execute real validation using `.kiro/PowerShell/Phase4Validator.ps1`:

```powershell
& "c:\Anand\Clarivex\Pervaxis\Code\pervaxis-forge\.kiro\PowerShell\Phase4Validator.ps1" `
  -SourcePath "output/Perpaxis.Forge.Reference.Domains.Customers.cs" `
  -OutputFormat "json" `
  -StrictMode $true
```

**Expected Output (JSON):**
```json
{
  "passed": 34,
  "failed_critical": 2,
  "failed_minor": 0,
  "passed_with_warnings": 0,
  "checks": [
    {"name": "Namespace_Perpaxis_Forge_Reference_Domains", "status": "PASS"},
    {"name": "Entity_Inherits_TenantEntity_Guid", "status": "FAIL_CRITICAL"},
    ...
  ]
}
```

## Approval Gate Structure

### Gate 1: BFF Acceptance (Before Staging)
- **Trigger:** After Phase 4 validation complete
- **Decision:** Approve for staging / Approve retry / Escalate
- **Safety:** Code cannot proceed without approval
- **Audit:** Decision logged with timestamp

### Gate 2: Final Integration (Before Delivery)
- **Trigger:** After BFF accepted
- **Decision:** Approve for integration / Reject
- **Safety:** Code cannot reach files without approval
- **Audit:** Decision logged with timestamp

## Error Handling & Retry

**Retry Logic:**
- Max 3 attempts per request
- Each attempt: regenerate with feedback from previous failure
- If max retries exceeded: escalate to user with recommendations
- Each retry requires explicit user approval before next attempt

**Escalation:**
- If 3 retries exhausted without passing
- Return report with:
  - All 3 failure outputs
  - Root cause analysis
  - Recommendations for fixing architecture
  - Option to restart with modified input

## Audit Trail

Every workflow maintains complete audit trail:
- Request timestamp and input
- Generation timestamp and output
- Validation timestamp and all 36 check results
- Each approval/denial decision with timestamp and reason
- Final status (APPROVED_FOR_INTEGRATION / REJECTED / ESCALATED)
- Retry attempts (attempt # / max 3)

**Example:**
```json
{
  "request_id": "uuid",
  "request_timestamp": "2026-12-25T14:30:00Z",
  "domain": "customers",
  "entity": "Customer",
  "generation": {
    "timestamp": "2026-12-25T14:30:05Z",
    "status": "COMPLETE",
    "code_lines": 245
  },
  "validation": {
    "timestamp": "2026-12-25T14:30:08Z",
    "passed": 34,
    "failed_critical": 2,
    "checks": [...]
  },
  "approval_1": {
    "timestamp": "2026-12-25T14:30:15Z",
    "checkpoint": "BFF_ACCEPTANCE",
    "decision": "APPROVE",
    "reason": "User approved staging"
  },
  "approval_2": {
    "timestamp": "2026-12-25T14:30:20Z",
    "checkpoint": "FINAL_INTEGRATION",
    "decision": "APPROVE",
    "reason": "User approved integration"
  },
  "final_status": "APPROVED_FOR_INTEGRATION"
}
```

## Extension Points (For Future)

This orchestrator is designed for future expansion:

- **UI Generation Validation** — Parallel validation of Angular UI code
- **Frappe DocType Validation** — Custom validation for Frappe extensions
- **Integration Testing** — Automated end-to-end testing
- **Database Migration** — Safe schema evolution with rollback

Each extension point will be its own subagent, invoked in parallel after BFF is validated.

---

## Key Differences from Python PoC

| Aspect | Python PoC | Kiro-Native |
|--------|-----------|-----------|
| **Language** | Python 3.11 | Markdown agent config + shell commands |
| **Discovery** | Manual invocation | Registered in `.kiro/agents/`, auto-discoverable |
| **Subagent invocation** | Mocked callbacks | Real `invoke_sub_agent()` to print-bff-crud-generator |
| **Phase 4 validation** | Mocked (36-check structure) | Real PowerShell script execution |
| **Approval gates** | Simulated in tests | Real user prompts via agent logic |
| **Audit trail** | In-memory logging | Persistent JSON reports |
| **Parallelization** | Sequential only | DAG execution (UI+Frappe parallel to BFF) |

---

## Implementation Checklist

### Phase 1: Agent Registration
- [ ] Create `.kiro/agents/print-full-stack-generator-orchestrator.md`
- [ ] Configure subagent permissions for `print-bff-crud-generator`
- [ ] Verify agent is discoverable: `kiro agents list`

### Phase 2: Request Validation & Input Handling
- [ ] Accept domain, entity, requirements structure
- [ ] Validate against Perpaxis BFF architecture spec
- [ ] Fail fast with clear error messages

### Phase 3: BFF Generation Delegation
- [ ] Implement real `invoke_sub_agent("print-bff-crud-generator", ...)` call
- [ ] Pass validated requirements to BFF generator
- [ ] Capture generated code and metadata
- [ ] Handle generation failures gracefully

### Phase 4: Phase 4 Validation Execution
- [ ] Create `.kiro/PowerShell/Phase4Validator.ps1` (or verify existing)
- [ ] Implement shell command invocation of PowerShell script
- [ ] Parse JSON validation output
- [ ] Collect all 36 check results

### Phase 5: Approval Gate Implementation
- [ ] Gate 1 (BFF Acceptance): Conditional approval logic
- [ ] Gate 2 (Final Integration): Final approval before delivery
- [ ] Implement retry logic (max 3 attempts)
- [ ] Implement escalation path

### Phase 6: Audit Trail & Reporting
- [ ] Create persistent audit trail (JSON)
- [ ] Report generation with compliance status
- [ ] Clear summary of validation results
- [ ] Actionable feedback for failures

### Phase 7: Testing
- [ ] Test 1: Request validation (invalid input)
- [ ] Test 2: Request validation (valid input)
- [ ] Test 3: Real BFF generator invocation (mocked for testing)
- [ ] Test 4: Phase 4 validation execution
- [ ] Test 5: Approval Gate 1 (Approve path)
- [ ] Test 6: Approval Gate 1 (Retry path)
- [ ] Test 7: Approval Gate 1 (Escalation path)
- [ ] Test 8: Approval Gate 2 (Approve path)
- [ ] Test 9: Approval Gate 2 (Reject path)
- [ ] Test 10: End-to-end happy path
- [ ] Test 11: End-to-end with retry and approval
- [ ] Test 12: Real code generation (Customer CRUD test run)

---

## Success Criteria

✅ Agent is discoverable: `invoke_sub_agent("print-full-stack-generator-orchestrator", ...)`  
✅ Real BFF generator invocation: Calls print-bff-crud-generator as subagent  
✅ Real Phase 4 validation: Executes PowerShell scripts, not mocked  
✅ Approval gates enforced: Code cannot reach integration without approvals  
✅ Non-compliant code rejected: Code=null on failure path  
✅ Audit trail complete: Every decision logged  
✅ End-to-end testing: 12 test scenarios passing  
✅ Ready for Customer CRUD: Safe to generate real module  

---

## References

- **Kiro Agent Documentation:** https://kiro.dev/docs/custom-agents.md
- **Subagent Invocation:** https://kiro.dev/docs/custom-agents/subagents.md
- **Perpaxis Architecture Spec:** `docs/PERPETAXIS_BFF_ARCHITECTURE_SPECIFICATION.md`
- **Phase 4 Validation Framework:** `docs/PHASE_4_VALIDATION_FRAMEWORK.md`
- **Python PoC Reference:** `C:\Anand\Practices\Play Around\frappe\orchestrator.py`

