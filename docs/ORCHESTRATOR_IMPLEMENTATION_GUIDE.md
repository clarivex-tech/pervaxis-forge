# Orchestrator Implementation Guide (Kiro-Native)

**Status:** Ready for implementation  
**Components:** 
1. Agent definition (registered ✓)
2. Validation framework (PowerShell, registered ✓)
3. Orchestrator logic (this guide)

---

## Component Overview

### 1. Agent Definition ✓
**File:** `.kiro/agents/print-full-stack-generator-orchestrator.md`
- Registered and discoverable
- Configured to invoke `print-bff-crud-generator` as subagent
- Permissions set for shell execution and file I/O

### 2. Phase 4 Validator ✓
**File:** `.kiro/PowerShell/Phase4Validator.ps1`
- 36 comprehensive checks for Perpaxis BFF architecture
- Returns JSON with detailed compliance report
- Exit code 0 = can proceed, 1 = cannot proceed

### 3. Orchestrator Workflow Logic (Implement Now)

---

## Orchestrator Workflow Implementation

The orchestrator implements a 6-stage workflow:

### Stage 1: Request Validation

**Input Specification:**
```
{
  "domain": "customers",           // e.g., "customers", "orders"
  "entity": "Customer",             // e.g., "Customer", "Order"
  "requirements": {
    "fields": [
      {"name": "Name", "type": "string", "required": true},
      {"name": "Email", "type": "string", "required": true}
    ],
    "relationships": [],            // Future: foreign keys
    "validations": []               // Future: custom rules
  }
}
```

**Validation Rules:**
1. `domain` must be lowercase alphanumeric (regex: `^[a-z][a-z0-9]*$`)
2. `entity` must be PascalCase (regex: `^[A-Z][a-zA-Z0-9]*$`)
3. `fields` array must not be empty
4. Each field must have `name` and `type`
5. Valid types: `string`, `int`, `long`, `guid`, `datetime`, `decimal`, `bool`

**Fail Fast Pattern:**
```
If validation fails:
  Return {
    status: "VALIDATION_FAILED",
    reason: "Domain must be lowercase alphanumeric",
    request_id: null
  }
  Exit without proceeding
```

**Success Pattern:**
```
If validation passes:
  Generate request_id = UUID
  Log: "Request validated: domain={domain}, entity={entity}"
  Proceed to Stage 2
```

---

### Stage 2: BFF Generation

**Real Subagent Invocation:**
```
invoke_sub_agent("print-bff-crud-generator", {
  domain: request.domain,
  entity: request.entity,
  requirements: request.requirements,
  spec: {
    architecture: "Perpaxis.Forge.Reference.Domains",
    validation_framework: "PHASE_4"
  }
})
```

**Capture Output:**
- Generated C# code
- Metadata (file path, namespace, class names)
- Generation timestamp

**Error Handling:**
```
If generator fails or returns error:
  Log error with timestamp
  Increment attempt counter
  If attempt < 3:
    Request: "Generator failed. Retry with same input?"
    If user approves: return to Stage 2 (retry)
    If user denies: Proceed to Stage 4 (escalation)
  If attempt >= 3:
    Escalate to user: "Generator failed 3 times. Cannot proceed."
    Return ESCALATED
```

**Success Pattern:**
```
If generator succeeds:
  Log: "Generated {lines_of_code} lines"
  Store code in temporary staging area
  Record generation_timestamp = now
  Proceed to Stage 3
```

---

### Stage 3: BFF Validation (Phase 4)

**Invoke PowerShell Validation:**
```powershell
$validation = & "c:\Anand\Clarivex\Pervaxis\Code\pervaxis-forge\.kiro\PowerShell\Phase4Validator.ps1" `
  -SourcePath $staging_path `
  -OutputFormat "json" `
  -StrictMode $false

$result = $validation | ConvertFrom-Json
```

**Parse Validation Results:**
```
{
  "passed": 34,
  "failed_critical": 2,
  "failed_minor": 0,
  "passed_with_warnings": 0,
  "checks": [
    {"name": "Namespace_...", "status": "PASS"},
    {"name": "Entity_Inherits_...", "status": "FAIL_CRITICAL"},
    ...
  ],
  "summary": {
    "total_checks": 36,
    "compliance_percentage": 94.4,
    "can_proceed": false  // Because failed_critical > 0
  }
}
```

**Decision Logic:**
```
If can_proceed (failed_critical == 0):
  Validation Status = PASS
  Proceed to Stage 4 with ACCEPT decision

If failed_critical > 0:
  Validation Status = FAIL_CRITICAL
  Log failures with detailed reasons
  Proceed to Stage 4 with RETRY decision

If failed_minor > 0 AND StrictMode == true:
  Validation Status = FAIL_MINOR (strict)
  Proceed to Stage 4 with RETRY decision

If passed_with_warnings > 0 AND failed_critical == 0:
  Validation Status = PASS_WITH_WARNINGS
  Log warnings
  Proceed to Stage 4 with WARNINGS
```

**Success Pattern:**
```
Log validation results:
  - Total checks: X
  - Passed: Y
  - Failed critical: Z
  - Compliance: XX.X%
Record validation_timestamp = now
Proceed to Stage 4
```

---

### Stage 4: Approval Gate #1 - BFF Acceptance

**Decision Point 1a: Validation PASS**
```
If Validation Status == PASS:
  Decision = "Approve for staging?"
  
  If User clicks APPROVE:
    Log: "User approved staging"
    Gate 1 Status = APPROVED
    Proceed to Stage 5
  
  If User clicks REJECT:
    Log: "User rejected staging"
    Gate 1 Status = REJECTED
    Clear staging area
    Return REJECTED_BY_USER with code=null
```

**Decision Point 1b: Validation FAIL_CRITICAL**
```
If Validation Status == FAIL_CRITICAL:
  attempt_count = current attempt number
  
  If attempt_count < 3:
    Decision = "Approve retry?" + list of failures
    
    If User clicks APPROVE_RETRY:
      Log: "User approved retry attempt {attempt_count+1}/3"
      Return to Stage 2 (regenerate)
    
    If User clicks ESCALATE:
      Log: "User escalated after {attempt_count} attempts"
      Proceed to Stage 4b (escalation)
    
    If User clicks REJECT:
      Log: "User rejected retry"
      Clear staging area
      Return REJECTED_BY_USER with code=null
  
  If attempt_count >= 3:
    Automatically proceed to Stage 4b (escalation)
```

**Decision Point 1c: Escalation Path**
```
If User escalates or max retries exceeded:
  Return ESCALATED with:
  {
    status: "ESCALATED",
    reason: "Failed validation after 3 attempts",
    failures: [
      {attempt: 1, failed_checks: [...], ...},
      {attempt: 2, failed_checks: [...], ...},
      {attempt: 3, failed_checks: [...], ...}
    ],
    recommendations: [
      "Check namespace: must be Perpaxis.Forge.Reference.Domains.Customers",
      "Entity must inherit from TenantEntity<Guid>",
      ...
    ],
    code: null  // Code NOT returned
  }
```

---

### Stage 5: Approval Gate #2 - Final Integration

**Decision Point 2: Final Approval**
```
If Gate 1 == APPROVED:
  Decision = "Approve for integration?"
  
  If User clicks APPROVE:
    Log: "User approved integration"
    Gate 2 Status = APPROVED
    Proceed to Stage 6
  
  If User clicks REJECT:
    Log: "User rejected integration"
    Clear staging area
    Return REJECTED_BY_USER with code=null
```

---

### Stage 6: Integration & Delivery

**Return Success Result:**
```
{
  status: "APPROVED_FOR_INTEGRATION",
  request_id: request_id,
  domain: request.domain,
  entity: request.entity,
  code: generated_code,
  metadata: {
    namespace: "Perpaxis.Forge.Reference.Domains.{Domain}",
    entity_class: request.entity,
    configuration_class: request.entity + "Configuration",
    module_class: request.entity + "Module",
    service_class: request.entity + "Service",
    lines_of_code: code.lines.count
  },
  validation_results: validation_summary,
  approval_gates: [
    {
      checkpoint: "BFF_ACCEPTANCE",
      decision: "APPROVE",
      timestamp: timestamp1
    },
    {
      checkpoint: "FINAL_INTEGRATION",
      decision: "APPROVE",
      timestamp: timestamp2
    }
  ],
  audit_trail: [
    {timestamp: T1, event: "REQUEST_VALIDATED", ...},
    {timestamp: T2, event: "GENERATION_STARTED", ...},
    {timestamp: T3, event: "GENERATION_COMPLETE", ...},
    {timestamp: T4, event: "VALIDATION_STARTED", ...},
    {timestamp: T5, event: "VALIDATION_COMPLETE", passed: 34, ...},
    {timestamp: T6, event: "GATE_1_REQUESTED", decision: "APPROVE", ...},
    {timestamp: T7, event: "GATE_2_REQUESTED", decision: "APPROVE", ...},
    {timestamp: T8, event: "DELIVERY_COMPLETE", ...}
  ]
}
```

---

## Approval Gate Implementation Details

### Gate 1: BFF Acceptance (Before Staging)

**When to Trigger:**
- After Phase 4 validation complete (always, regardless of pass/fail)

**UI Presentation:**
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

**Decision Outcomes:**
- **APPROVE:** Code passes validation; proceed to Gate 2
- **APPROVE_RETRY:** Code failed; regenerate (max 3 total)
- **ESCALATE:** Give up; return detailed failure report
- **REJECT:** Don't want this code; return REJECTED_BY_USER

### Gate 2: Final Integration (Before Delivery)

**When to Trigger:**
- After Gate 1 APPROVED (and only if Gate 1 approved)

**UI Presentation:**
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

**Decision Outcomes:**
- **APPROVE:** Code is returned and ready for integration
- **REJECT:** Don't want this code; return REJECTED_BY_USER with code=null

---

## Audit Trail Implementation

**Every workflow must maintain audit trail with these events:**

```
REQUEST_VALIDATED
  - timestamp
  - domain, entity
  - request_id assigned

GENERATION_STARTED
  - timestamp
  - attempt_number (1-3)

GENERATION_COMPLETE
  - timestamp
  - lines_of_code
  - staging_path

VALIDATION_STARTED
  - timestamp

VALIDATION_COMPLETE
  - timestamp
  - passed, failed_critical, failed_minor
  - all 36 check results

GATE_1_REQUESTED
  - timestamp
  - validation_status (PASS, FAIL_CRITICAL, PASS_WITH_WARNINGS)
  - attempt_number

GATE_1_DECISION
  - timestamp
  - decision (APPROVE, APPROVE_RETRY, ESCALATE, REJECT)
  - reason (user-provided if available)

GENERATION_RETRY (if applicable)
  - timestamp
  - attempt_number
  - feedback from previous failure

GATE_2_REQUESTED
  - timestamp

GATE_2_DECISION
  - timestamp
  - decision (APPROVE, REJECT)
  - reason (user-provided if available)

DELIVERY_COMPLETE or ESCALATED
  - timestamp
  - final_status
  - code availability (code returned or code=null)
```

---

## Error Cases & Handling

### Case 1: Generator Fails
```
Generator throws exception or returns error
→ Log error
→ Increment attempt counter
→ If attempt < 3: Offer RETRY
→ If attempt >= 3: Offer ESCALATE
```

### Case 2: Validation Fails
```
Validation reports failed_critical > 0
→ Log failures with reasons
→ Offer: APPROVE_RETRY (up to 3 total) or ESCALATE
→ Each retry regenerates code with feedback
```

### Case 3: User Rejects Gate 1
```
User clicks REJECT on BFF Acceptance
→ Log rejection
→ Clear staging area
→ Return REJECTED_BY_USER with code=null
→ Do NOT proceed to Gate 2
```

### Case 4: User Rejects Gate 2
```
User clicks REJECT on Final Integration
→ Log rejection
→ Clear staging area
→ Return REJECTED_BY_USER with code=null
→ Do NOT return code
```

### Case 5: Max Retries Exhausted
```
Generator fails 3 times
→ Log all 3 failures
→ Automatically offer ESCALATE
→ Return ESCALATED with recommendations
→ code=null (no code returned)
```

---

## Safety Guarantees

✅ **Non-compliant code CANNOT reach integration:**
- Code only returned if ALL gates approve
- Each gate is an explicit user decision
- Code is null if any gate rejects

✅ **Audit trail is complete:**
- Every decision logged with timestamp
- Every validation result recorded
- Retry attempts tracked

✅ **User always has control:**
- Explicit approval required at each gate
- User can REJECT at any point
- User can request escalation if unsure

---

## Integration with User Workflow

### When User Requests Full-Stack Generation:
```
User: "Generate Customer CRUD for Perpaxis"

Orchestrator:
  Stage 1: Validate request structure ✓
  Stage 2: Invoke print-bff-crud-generator (real subagent) ✓
  Stage 3: Run Phase 4 validation (real PowerShell)
  Stage 4: Request approval (Gate 1)
  Stage 5: Request final approval (Gate 2)
  Stage 6: Return approved code

User sees:
  - Generation progress
  - Validation results with 36 checks
  - Two approval checkpoints
  - Final artifact with metadata
```

---

## Testing Strategy

### Test 1: Request Validation
- Input: Valid request
- Expected: Passes validation, proceeds to Stage 2

### Test 2: Request Validation Failure
- Input: Invalid domain (uppercase)
- Expected: VALIDATION_FAILED, code=null

### Test 3: Real Subagent Invocation
- Invoke orchestrator with real print-bff-crud-generator
- Expected: Orchestrator receives generated code (not mocked)

### Test 4: Phase 4 Validation
- Input: Generated code from print-bff-crud-generator
- Expected: PowerShell script runs, returns JSON with 36 checks

### Test 5: Approval Gate 1 - Approve
- Validation PASS, user clicks APPROVE
- Expected: Proceeds to Stage 5

### Test 6: Approval Gate 1 - Retry
- Validation FAIL_CRITICAL, user clicks APPROVE_RETRY
- Expected: Returns to Stage 2, regenerates

### Test 7: Approval Gate 1 - Escalate
- Validation FAIL_CRITICAL (attempt 3), user escalates
- Expected: Returns ESCALATED with recommendations, code=null

### Test 8: Approval Gate 2 - Approve
- Gate 1 approved, user clicks APPROVE
- Expected: Returns APPROVED_FOR_INTEGRATION with code

### Test 9: Approval Gate 2 - Reject
- Gate 1 approved, user clicks REJECT
- Expected: Returns REJECTED_BY_USER, code=null

### Test 10: End-to-End Happy Path
- Full workflow: Valid request → Generate → Validate (PASS) → Approve (Gate 1) → Approve (Gate 2) → Delivery
- Expected: APPROVED_FOR_INTEGRATION with complete code and metadata

### Test 11: End-to-End with Retry
- Full workflow with 1 retry: Generate (fail) → Retry → Generate (pass) → Validate → Gate 1 → Gate 2
- Expected: APPROVED_FOR_INTEGRATION after retry

### Test 12: Real Customer CRUD Generation
- Request: Customer entity with Name, Email, Phone fields
- Expected: Generated code passes all Phase 4 checks, ready for integration

---

## Success Criteria

✅ Orchestrator is discoverable as Kiro agent  
✅ Real `print-bff-crud-generator` invocation works  
✅ Phase 4 validation executes real PowerShell, not mocked  
✅ Approval gates prevent non-compliant code from reaching integration  
✅ Audit trail documents every decision  
✅ 12 test scenarios all passing  
✅ Customer CRUD can be safely generated

