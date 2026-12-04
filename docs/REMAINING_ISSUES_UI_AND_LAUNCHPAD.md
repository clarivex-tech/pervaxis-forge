# Remaining 5 Issues - Chat UI & Launchpad Enhancements

**Status:** Analysis and implementation guidance for Chat UI components and Launchpad wizard

## Remaining Issues

### #9: Chat UI - Replace Text with Icons ⏳
**Type:** UI/UX Enhancement  
**Component:** Chat message action buttons  
**Status:** Requires new Angular component

**Changes Needed:**
Replace text labels with icons in chat message component:
- "Copy" → 📋 (clipboard icon) 
- "Helpful" → 👍 (thumbs up)
- "Not helpful" → 👎 (thumbs down)  
- "Sources" → 📄 (document icon)

**Implementation Location:**
```
perpaxis-forge-launchpad/apps/launchpad/src/app/
  features/
    chat/
      components/
        chat-message/
          chat-message.component.ts
          chat-message.component.html
          chat-message.component.scss
```

**What to Do:**
1. Find or create `chat-message.component.html`
2. Replace text with PrimeNG icons or Material icons:
   ```html
   <!-- Before -->
   <button>Copy</button>
   <button>Helpful</button>
   
   <!-- After -->
   <button>
     <i class="pi pi-copy"></i>
     <span class="tooltip">Copy</span>
   </button>
   ```
3. Add title/tooltip for accessibility
4. Update styling for icon-only buttons

**Icon Libraries Available (choose one):**
- PrimeNG icons: `pi pi-copy`, `pi pi-thumbs-up-fill`, `pi pi-thumbs-down-fill`, `pi pi-file`
- Material icons: `content_copy`, `thumb_up`, `thumb_down`, `article`
- Bootstrap icons (if available)

---

### #10: Chat UI - Add Avatars to Messages ⏳
**Type:** UI/UX Enhancement  
**Component:** Chat message display  
**Status:** Requires new Angular component

**Changes Needed:**
Display user and AI avatars for each message in conversation:
- **User Message:** User avatar (left side, blue tint)
- **AI Message:** Assistant avatar (right side, default color)

**Implementation Location:**
```
perpaxis-forge-launchpad/apps/launchpad/src/app/
  features/
    chat/
      components/
        chat-message-list/
          chat-message-list.component.ts
          chat-message-list.component.html
          chat-message-list.component.scss
```

**What to Do:**
1. Find chat message list/container component
2. Add avatar display logic:
   ```html
   <div class="message-row" [class.user]="message.role === 'user'">
     <div class="avatar">
       <img [src]="message.role === 'user' ? userAvatar : aiAvatar" 
            [alt]="message.role === 'user' ? 'User' : 'Assistant'" />
     </div>
     <div class="message-content">
       {{ message.text }}
     </div>
   </div>
   ```
3. Add CSS for layout (flex, alignment)
4. Set avatar sources:
   - User: From Cognito user profile or default
   - AI: Static asset (e.g., `/assets/images/ai-avatar.png`)

**Avatar Asset:**
Create or add: `perpaxis-forge-launchpad/apps/launchpad/src/assets/images/ai-avatar.png`

**Styling Example:**
```scss
.message-row {
  display: flex;
  gap: 12px;
  margin-bottom: 16px;
  
  &.user {
    flex-direction: row-reverse;
    
    .avatar {
      background: #e3f2fd;
    }
  }
  
  .avatar {
    width: 36px;
    height: 36px;
    border-radius: 50%;
    overflow: hidden;
    flex-shrink: 0;
    
    img {
      width: 100%;
      height: 100%;
      object-fit: cover;
    }
  }
}
```

---

### #12: Launchpad Wizard - AWS Account ID Input ⏳
**Type:** Launchpad Feature  
**Location:** Print generation wizard  
**Status:** Requires Launchpad codebase investigation

**Changes Needed:**
Add AWS Account ID as input field in Launchpad print generation wizard.

**Currently:**
- Forge generates prints with hardcoded AWS account
- Or uses default from configuration
- User cannot specify AWS account during print creation

**Desired Behavior:**
1. User opens Launchpad print wizard
2. Wizard asks: "Which AWS Account?" 
3. User selects or types AWS account ID
4. Generated print uses that account ID in:
   - `.forge-print.json` → `awsAccountId`
   - `manifest.json` → `awsAccountId`
   - Generated code comments

**Implementation Location:**
```
perpaxis-forge-launchpad/apps/launchpad/src/app/
  features/
    prints/
      print-wizard/
        [steps]/
          aws-config.component.ts     (new or modify existing)
          aws-config.component.html   (new or modify existing)
```

**Steps:**
1. Find print wizard component hierarchy
2. Add AWS account input field (select or text input)
3. Store in wizard state: `wizardState.awsAccountId`
4. Pass to print generation service
5. Update service to include in generated `.forge-print.json`

**Data to Capture:**
```typescript
interface PrintGenerationRequest {
  name: string;
  projectName: string;
  namespace: string;
  awsAccountId: string;        // NEW
  awsRegion?: string;
  // ... other fields
}
```

---

### #13: Launchpad Wizard - Chat Enablement Toggle ⏳
**Type:** Launchpad Feature  
**Location:** Print generation wizard  
**Status:** Requires Launchpad codebase investigation

**Changes Needed:**
Add Chat feature toggle in Launchpad print generation wizard.

**Currently:**
- Chat is included in all generated prints
- Cannot be disabled during generation

**Desired Behavior:**
1. User opens Launchpad print wizard
2. Wizard asks: "Enable Chat Features?" (Yes/No toggle)
3. If Yes:
   - Include Chat domain in generated print
   - Configure Bedrock integration
   - Include KB retriever
4. If No:
   - Skip Chat domain
   - Reduce generated code/dependencies

**Implementation Location:**
```
perpaxis-forge-launchpad/apps/launchpad/src/app/
  features/
    prints/
      print-wizard/
        [steps]/
          features.component.ts       (new or modify existing)
          features.component.html     (new or modify existing)
```

**Steps:**
1. Find or create features selection step in wizard
2. Add checkbox/toggle for "Chat Features"
3. Add checkbox/toggle for "KB Retrieval" (sub-option)
4. Store in wizard state: `wizardState.enableChat`, `wizardState.enableKB`
5. Pass to print generation service
6. Update templates to conditionally include Chat domain

**Data to Capture:**
```typescript
interface PrintGenerationRequest {
  name: string;
  projectName: string;
  namespace: string;
  features: {
    chat: boolean;              // NEW
    knowledgeBase: boolean;     // NEW
    entitlements: boolean;
    workflow: boolean;
    // ... other features
  }
}
```

**Template Conditional:**
```scriban
{{- if model.manifest.has_chat }}
using {{ model.names.namespace }}.Domains.Chat;
{{- end }}
```

---

## Implementation Priority

**High Priority (Do First):**
1. #12 - AWS Account ID in Launchpad (security/multi-account requirement)
2. #13 - Chat Enablement Toggle (reduces bloat for non-chat prints)

**Medium Priority (Nice to Have):**
3. #9 - Replace Text with Icons (UX improvement)
4. #10 - Add Avatars (UX improvement)

---

## Implementation Guide by Component

### For Chat UI (#9, #10):
1. Locate chat components in launchpad
2. Identify button/message display patterns
3. Add PrimeNG icon imports if needed
4. Update templates with icons and avatars
5. Update styles for icon button layout
6. Test accessibility (tooltips, alt text)

### For Launchpad Wizard (#12, #13):
1. Find print wizard component in launchpad
2. Identify wizard step structure
3. Add new steps or extend existing steps
4. Update form model to include new fields
5. Pass fields to print generation service
6. Update Press templates to use flags (Scriban conditionals)
7. Test print generation with new options

---

## Testing Checklist

- [ ] Chat icons display correctly on all screen sizes
- [ ] Avatars show for both user and AI messages
- [ ] Icons have hover tooltips
- [ ] AWS Account ID input validates format
- [ ] Chat toggle includes/excludes Chat domain
- [ ] Generated prints respect toggle settings
- [ ] All Scriban conditionals resolve correctly

---

## Files Likely Affected

**Chat UI:**
- `perpaxis-forge-launchpad/apps/launchpad/src/app/features/chat/components/**`
- `perpaxis-forge-launchpad/apps/launchpad/src/assets/images/`

**Launchpad Wizard:**
- `perpaxis-forge-launchpad/apps/launchpad/src/app/features/prints/print-wizard/**`
- `perpaxis-forge-launchpad/apps/launchpad/src/services/print-generation.service.ts`

**Press Templates:**
- `perpaxis-forge-api/src/Pervaxis.Forge.Engine/Templates/rest-api/src/__PROJECT__/Domains/Chat/**`

---

## Status Summary

| Issue | Type | Scope | Difficulty | Estimate |
|-------|------|-------|------------|----------|
| #9 Icons | UI | Chat component | Easy | 2-4 hrs |
| #10 Avatars | UI | Chat component | Medium | 3-5 hrs |
| #12 AWS Account | Feature | Launchpad wizard | Medium | 4-6 hrs |
| #13 Chat Toggle | Feature | Launchpad wizard | Medium | 4-6 hrs |

**Total Remaining: ~15-20 hours of development**

---

## Next Steps

1. **For Chat UI:** Locate and examine chat components in launchpad
2. **For Launchpad:** Examine print wizard structure and generation service
3. **Create Issues:** File GitHub issues for #9-13 with this implementation guide
4. **Assign:** Assign to frontend/full-stack developers
5. **Review:** These features can be developed in parallel with API template fixes

---

**Last Updated:** 2026-12-03  
**Related Issues:** #272 (Press template fixes PR)  
**Blocked By:** None  
**Blocks:** Chat and print generation features in Phase I
