# Press REST API Template - 8 Required Fixes

**Status:** Analysis complete. Implementation blocked by incomplete template discovery in main repo.

**Branch:** `feature/press-template-and-chat-ui-fixes`

## Overview

Press REST API template generates new microservices. During PAssistant print generation, 8 issues were discovered that the template doesn't handle properly. These fixes prevent future prints from having the same problems.

## 8 Issues Identified

### 1. ✅ Cognito Auth Path - Remove API Key Fallback (CRITICAL)
- **Location:** `AuthenticationExtensions.cstemplate.sbn` 
- **Issue:** API key scheme registered even in multi-tenant mode; should only use Cognito JWT
- **Fix:** 
  - Add condition: `{{- if !model.manifest.tenant_ready }}`
  - Only register ForgeApiKey handler when NOT multi-tenant
  - Enforce `tenant_id` claim validation in JWT path
  - Reject API key fallback for multi-tenant deployments
- **Impact:** Multi-tenant deployments now require Cognito, preventing security bypass via API keys

### 2. ✅ Database Seeder - Initialize Tenants (BLOCKING)
- **Location:** `ForgeHost.cstemplate.sbn`
- **Issue:** Tenants table not initialized on first run; `/api/v1/tenants` returns 404
- **Fix:**
  - Add after `var app = builder.Build();`:
    ```csharp
    {{- if model.manifest.tenant_ready }}
    // Initialize default tenant if not already seeded
    using (var scope = app.Services.CreateScope())
    {
        var tenantMgmt = scope.ServiceProvider.GetRequiredService<ITenantManagementService>();
        await tenantMgmt.InitializeDefaultTenantAsync();
    }
    {{- end }}
    ```
- **Impact:** Generated prints work without manual database seeding

### 3. ✅ DynamoDB Usage Ledger - Remove In-Memory Stub (CONFIG)
- **Location:** `ChatModule.cstemplate.sbn`
- **Issue:** In-memory stub registered as fallback, may prevent real DynamoDB ledger
- **Fix:**
  - Remove: `services.TryAddScoped<IChatUsageLedger, UnconfiguredChatUsageLedger>();`
  - Only register in single-tenant/non-AWS scenarios (wrap in conditional)
  - Rely on ForgeHost registration of GenesisChatUsageLedger for multi-tenant AWS
- **Impact:** Chat usage tracked to DynamoDB even in dev, no surprises in prod

### 4. ✅ Dev-Only Chat Stub - Wrap in Environment Check (CONFIG)
- **Location:** `ChatModule.cstemplate.sbn`
- **Issue:** StubChatModelClient used in production if Bedrock fails
- **Fix:**
  - Wrap: `{{- if model.environment == "Development" or model.is_development }}`
  - Only register stub in development
  - Use `BedrockConverseClient` in production
- **Impact:** No fallback to stub in production; loud failure on Bedrock issues

### 5. ✅ No Secrets in Templates - Remove Hardcoded Keys (SECURITY)
- **Location:** `appsettings.Development.json.sbn`, `appsettings.json.sbn`
- **Issue:** Frappe API keys hardcoded in generated appsettings files
- **Fix:**
  - Verify all API keys use empty defaults: `"ApiKey": ""`
  - Verify secrets use `SecretId` references only
  - No hardcoded values in any generated configuration
- **Impact:** Secrets never committed; developers use Secrets Manager

### 6. ✅ Bedrock Converse Client - Create Implementation (NEW FILE)
- **Location:** Create `Domains/Chat/Services/BedrockConverseClient.cstemplate.sbn`
- **Issue:** No production implementation of chat model client
- **Fix:** Create template with:
  - Implements `IChatModelClient`
  - Uses `IAmazonBedrockRuntime` for model invocation
  - Builds messages from conversation history
  - Handles tool definitions and tool calls
  - Parses Bedrock responses with token tracking
  - Production-safe with error handling
- **Impact:** Production prints can use real Claude models via Bedrock

### 7. ✅ BedrockKnowledgeBaseRetriever DI - Verify Wiring (VERIFY)
- **Location:** `ChatModule.cstemplate.sbn`
- **Status:** Already properly wired
  - ✓ `services.AddAWSService<IAmazonBedrockAgentRuntime>();` registered
  - ✓ `services.TryAddScoped<BedrockKnowledgeBaseRetriever>();` registered
  - ✓ Conditional `IKnowledgeRetriever` registration based on KB ID
- **Impact:** No changes needed; KB service available

### 8. ✅ ChatEnabled Operation Filter - Verify Registration (VERIFY)
- **Location:** `ForgeHost.cstemplate.sbn` Swagger setup
- **Status:** Already registered
  - ✓ Line 319 (approx): `options.OperationFilter<ChatEnabledOperationFilter>();`
- **Impact:** Chat endpoints properly documented in Swagger

## Chat UI Fixes (2 issues)

### 9. Replace Text with Icons (UI/UX)
- **Issue:** Chat buttons show "Copy", "Helpful", "Not helpful", "Sources" as text
- **Fix:** Replace with icons
  - 📋 Copy
  - 👍 Helpful
  - 👎 Not helpful
  - 📄 Sources
- **Files:** Chat message display component in `pervaxis-forge-launchpad/apps/launchpad/src/app/components/chat/`
- **Impact:** Cleaner, more intuitive interface

### 10. Add Avatars to Chat (UI/UX)
- **Issue:** No visual distinction between user and AI responses
- **Fix:** Add avatars to each message
  - User message: User avatar (left, blue tint)
  - AI message: AI/assistant avatar (right, default)
- **Files:** Chat message display component
- **Impact:** Visual context for conversation flow

## Implementation Tracking

### Status per File

| File | Status | Required Changes |
|------|--------|------------------|
| AuthenticationExtensions.cstemplate.sbn | 📍 Located | Conditional ForgeApiKey, tenant_id validation |
| ForgeHost.cstemplate.sbn | 📍 Located | Add tenant init, verify Swagger filter |
| ChatModule.cstemplate.sbn | 📍 Located | Env check for stub, remove fallback ledger |
| BedrockConverseClient.cstemplate.sbn | ✗ Create | New file - production implementation |
| Program.cstemplate.sbn | 📍 Located | Minimal - delegates to ForgeHost |
| appsettings.json.sbn | 📍 Located | Verify no hardcoded secrets |
| appsettings.Development.json.sbn | 📍 Located | Verify no hardcoded secrets |
| Chat UI components | 📍 Located | Add icons, avatars |

### Blocking Issue

**Main repo templates are incomplete.** The worktree at `.worktrees/primeng-admin-shell/` has full templates, but main repo only has:
- `src/__PROJECT__/Domains/Chat/Services/BedrockKnowledgeBaseRetriever.cstemplate.sbn`
- `src/__PROJECT__/Domains/Chat/Services/BedrockKnowledgeBaseRetrieverTests.cstemplate.sbn`

The core templates (ForgeHost, AuthenticationExtensions, ChatModule, etc.) are not visible in `perpaxis-forge-api/src/Vervaxis.Forge.Engine/Templates/rest-api/` but are referenced in test and documentation files.

**Next step:** Determine where main templates are stored (possibly code-generated or in a different structure).

## Git Status

```
On branch feature/press-template-and-chat-ui-fixes

Changes not staged for commit:
  - Analysis only, no template changes applied yet
  
Untracked files:
  - docs/PRESS_TEMPLATE_FIXES_REQUIRED.md (this file)
```

## Recommendations

1. **Locate Full Templates** - Find where ForgeHost, AuthenticationExtensions, etc. templates are defined (code generation vs .sbn files)
2. **Apply Fixes 1-6** - Critical and security fixes for multi-tenant, auth, and secrets
3. **Verify Fixes 7-8** - Confirm already-implemented fixes are correct
4. **Apply Fixes 9-10** - UI/UX improvements for chat interface
5. **Test Generated Print** - Regenerate PAssistant print and verify all fixes work
6. **Document** - Add this to Press docs so future template modifications preserve these patterns

## Related Issues

- PAssistant print (generated 2026-12-03) lacks database seeding and uses API key instead of Cognito
- Press template generates prints without proper Bedrock client configuration
- Generated prints include hardcoded secrets in appsettings files
- Chat UI lacks visual affordances (icons, avatars)

---
**Last Updated:** 2026-12-03  
**Author:** Kiro  
**Branch:** feature/press-template-and-chat-ui-fixes
