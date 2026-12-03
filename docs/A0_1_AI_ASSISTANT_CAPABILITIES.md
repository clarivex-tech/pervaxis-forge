# A0.1 Genesis IAIAssistant: streaming, tools and Guardrails

**Question:** Does Genesis `IAIAssistant` support streaming, tool use and Bedrock Guardrails?

**Decision:** No, on all three. Phase I Part 2 builds a dedicated Bedrock Converse client behind `IChatModelClient`. `IAIAssistant` is not used by chat.

## Proof

| Capability | `IAIAssistant` | Genesis AWS provider | Core `Pervaxis.Core.AI` Bedrock client | Verdict |
|---|---|---|---|---|
| Streaming | No | No: `InvokeModelAsync` only | No: `ConverseAsync` only, no `ConverseStreamAsync` | **No** |
| Tool use | No | No: no `toolConfig`, no `tools` in request body | No: no `ToolConfiguration` or tool-use parsing | **No** |
| Bedrock Guardrails | No | No: no `guardrailConfig`, no guardrail identifier or version option | No: its "guardrail" is a custom `IAiGuardrailPolicy` run in code | **No** |

Evidence, from the repos under `Code\`:

- `Core\src\Pervaxis.Core.Abstractions\Genesis\Modules\IAIAssistant.cs`: only `GenerateTextAsync`, `GenerateEmbeddingAsync` and `GenerateImageAsync`.
- `Genesis\src\Pervaxis.Genesis.AIAssistance.AWS\Providers\BedrockAIAssistantProvider.cs`: `GenerateTextAsync` calls `InvokeModelAsync` (around line 171) and reads the full body. `BuildClaudeRequest` (around line 390) sends no `tools` field.
- `Genesis\src\Pervaxis.Genesis.AIAssistance.AWS\Options\AIAssistanceOptions.cs`: model IDs, temperature, token limits, retries and timeout. No guardrail or tool options.
- `Genesis\tests\Pervaxis.Genesis.AIAssistance.AWS.Tests`: tests cover text, embedding, image, constructors and `Dispose`. No streaming, tool or guardrail test.
- `Core\src\Pervaxis.Core.AI\Providers\Bedrock\BedrockClient.cs`: `ConverseAsync` (around line 166). Guardrail check is the custom policy around lines 85–91. A search for `ConverseStream`, `ToolConfiguration`, `ToolUse` and `GuardrailConfig` returned no matches.

Genesis does not reference `Pervaxis.Core.AI`, so the Converse code is not reachable through `IAIAssistant`.

## Consequences for Phase I

- Build a new Bedrock Runtime client using `ConverseStream` with a `toolConfig` and a `guardrailConfig`. Put it behind the existing `IChatModelClient` contract.
- Keep the stub model client for all non-Bedrock development.
- Guardrails must be the managed Bedrock Guardrails service, not the in-code policy in Core, which is not sufficient for this requirement.

## Open items

- Confirm the Bedrock region and model supports `ConverseStream` with tools and guardrails before the Part 2 build starts.
- Set up a guardrail resource in the target AWS account.
