<!-- markdownlint-disable-file -->
# Subagent Research: Plan Validation Findings

## Research Topics

Validate four planning files for completeness, correctness, and alignment with research:

1. Research document: `.copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md`
2. Implementation plan: `.copilot-tracking/plans/2026-04-01/a2ui-agent-framework-plan.instructions.md`
3. Implementation details: `.copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md`
4. Planning log: `.copilot-tracking/plans/logs/2026-04-01/a2ui-agent-framework-log.md`

---

## Validation Results

### Overall Status: **FAIL**

Two critical and three major findings require correction before implementation.

---

## Critical Findings (Blocking)

### C-01: DI Registration Type Mismatch — Will Cause Runtime Failure

**Location**: Details file L619 (`builder.Services.AddSingleton(agent)`) and L660 (`AIAgent agent` parameter)

`AsAIAgent()` returns `ChatClientAgent`. The call `builder.Services.AddSingleton(agent)` uses C# type inference, registering the service as `ChatClientAgent`. However, the endpoint signatures in Steps 5.2 (L660) and 5.3 (L715) request `AIAgent` via DI:

```csharp
app.MapPost("/api/a2ui", async (A2UIPromptRequest request, AIAgent agent) =>
```

DI will fail to resolve `AIAgent` because it was registered as `ChatClientAgent`.

**Fix**: Change L619 to:
```csharp
builder.Services.AddSingleton<AIAgent>(agent);
```

Or change endpoint parameters to `ChatClientAgent agent`.

### C-02: All Plan-to-Details Cross-Reference Line Numbers Are Wrong

**Location**: Plan file, Implementation Checklist (all 10 step references)

Every cross-reference from the plan to the details file has incorrect line numbers. The details file was likely edited after the plan was written, shifting content. Comparison:

| Plan Step | Plan Says | Actual Lines |
|-----------|-----------|-------------|
| Step 1.1 | Lines 14-48 | L14-L56 |
| Step 1.2 | Lines 50-72 | L57-L93 |
| Step 1.3 | Lines 74-92 | L94-L119 |
| Step 2.1 | Lines 94-195 | L124-L219 |
| Step 2.2 | Lines 197-222 | L220-L251 |
| Step 3.1 | Lines 224-310 | L256-L425 |
| Step 4.1 | Lines 312-410 | L430-L571 |
| Step 5.1 | Lines 412-480 | L576-L644 |
| Step 5.2 | Lines 482-520 | L645-L701 |
| Step 5.3 | Lines 522-555 | L702-L751 |

Step 1.1's start happens to match (L14), but every other reference is incorrect. An implementor following these cross-references will land in the wrong content.

**Fix**: Update all 10 line range references in the plan's Implementation Checklist to match actual line positions.

---

## Major Findings (Should Fix)

### M-01: Missing `using OpenAI.Chat;` Directive in Step 5.1 Code

**Location**: Details file L585-L590 (using statements in Step 5.1)

The subagent verification (agent-framework-api-verification.md L165-L170) confirms `AsAIAgent()` is declared in `namespace OpenAI.Chat;`. C# extension method resolution requires the namespace to be in scope via a `using` directive. The code sample imports:

```csharp
using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
```

`using OpenAI.Chat;` is missing. Without it, `chatClient.AsAIAgent(...)` will fail to compile with error CS1061 ("ChatClient does not contain a definition for AsAIAgent").

The subagent verification itself has a misleading note: "appears directly on ChatClient instances without additional using statements" — this is incorrect for C# extension method resolution.

**Fix**: Add `using OpenAI.Chat;` to the using block in Step 5.1.

### M-02: `response.Text` Parsing of Tool Results Is Unverified

**Location**: Details file L660-L672 (Step 5.2, JSON parse of `response.Text`) and L715-L727 (Step 5.3)

The endpoint code assumes the function tool's `List<A2UIMessage>` return value will appear in `response.Text` as valid JSON:

```csharp
var messages = JsonSerializer.Deserialize<List<A2UIMessage>>(response.Text, jsonOptions);
```

The planning log (DR-05, WI-04) correctly flags this as unverified. However, this is a major risk because:
- If tool results are NOT in `response.Text`, the endpoint will always hit the `catch (JsonException)` fallback, producing generic text responses instead of A2UI.
- This would silently break the core requirement (A2UI output) while appearing to work (returns valid HTTP 200).

The fallback should at minimum log a warning when it activates.

**Fix**: Add logging in the `catch` block. Document that runtime verification (WI-04) should be elevated to a pre-launch blocker rather than follow-on work.

### M-03: Details File Phase 6 (Validation) Has Minimal Detail

**Location**: Details file L752-L775

Phase 6 Steps 6.1, 6.2, and 6.3 have only 2-3 lines each with no code examples, specific validation commands, or success criteria matching the detail level of Phases 1-5. For example, Step 6.1 doesn't specify what HTTP request to make for smoke testing, what response to validate, or what the expected A2UI output shape should be.

**Fix**: Add concrete validation steps: specific `dotnet build` expected output, a sample `curl` request, and expected response shape for smoke testing.

---

## Minor Findings (Nice to Fix)

### m-01: Plan applyTo Frontmatter References Nonexistent Path

**Location**: Plan file L2 (YAML frontmatter)

```yaml
applyTo: '.copilot-tracking/changes/2026-04-01/a2ui-agent-framework-changes.md'
```

This path doesn't exist yet (will be created during implementation). This is intentionally valid per the plan tracking pattern, but worth noting that the `applyTo` directive will not activate until the implementor creates that file.

### m-02: Research Document Line References in Details File Are Approximate

**Location**: Details file, various "Context references" sections

References like "Lines 85-100", "Lines 230-280" in the research document are approximate pointers, not exact anchors. The research document is a continuous markdown file without line-number-stable structure. These will drift as the research document is edited.

### m-03: Component Count Inconsistency in Planning Log DR-01

**Location**: Planning log DR-01

States "only 10 are modeled" and lists: Text, TextField, Button, Column, Row, Card, DateTimeInput, CheckBox, Image, Divider. However, the details file Step 2.1 (L124-L219) also defines records for `ModalComponent`, `SliderComponent`, and `ListComponent` — bringing the count to 13, not 10. The builder service (Phase 3) also has methods for several of these. Update DR-01 to reflect the actual count.

### m-04: Plan Dependencies Section Omits `Microsoft.Agents.AI.Abstractions`

**Location**: Plan file Dependencies section

The subagent verification confirms `Microsoft.Agents.AI.Abstractions` (1.0.0-rc5) provides `AIAgent` base class. It is likely a transitive dependency of `Microsoft.Agents.AI`, but should be listed if it provides types used directly in the code (e.g., `AIAgent` in endpoint parameters).

### m-05: No `NuGet.config` Guidance for Prerelease Packages

**Location**: Details file Step 1.1 (last note before Success criteria, ~L45)

Notes that "The project may need a NuGet.config or `--prerelease` flag for restore" but doesn't provide a `NuGet.config` file or the exact `dotnet restore` command. Since `Microsoft.Agents.AI` packages are 1.0.0-rc5 (prerelease), `dotnet restore` will not find them by default. The plan Step 1.4 says "Run `dotnet restore` and confirm no errors" but this will fail without prerelease configuration.

---

## Completeness Checklist Results

| Criterion | Status | Notes |
|-----------|--------|-------|
| All user requirements addressed | **PASS** | All 4 requirements map to plan phases |
| Template markers replaced | **PASS** | No `{{...}}` markers found |
| Cross-references valid | **FAIL** | C-02: All 10 line references are wrong |
| Dependencies listed completely | **PASS** | Minor: m-04 about abstractions package |
| Success criteria measurable/traceable | **PASS** | 6 criteria with requirement traceability |

## Research Alignment Checklist Results

| Criterion | Status | Notes |
|-----------|--------|-------|
| Package versions match verified | **PASS** | All versions match subagent corrections |
| API usage matches verified signatures | **PASS** | `ChatClient.AsAIAgent()` correctly used |
| Architecture aligns with research | **PASS** | Custom REST endpoint as selected |
| Unaddressed items (DR-*) documented | **PASS** | DR-01 through DR-06 in planning log |
| Plan deviations (DD-*) documented | **PASS** | DD-01 through DD-03 with rationale |

## Technical Correctness Checklist Results

| Criterion | Status | Notes |
|-----------|--------|-------|
| Correct namespaces | **FAIL** | M-01: Missing `using OpenAI.Chat;` |
| Agent creation pattern | **FAIL** | C-01: DI type mismatch |
| A2UI message format | **PASS** | v0.8 messages correct |
| Request/response pattern | **PASS** | POST endpoints, no streaming |
| JSON serialization options | **PASS** | camelCase + null exclusion |

## Plan Quality Checklist Results

| Criterion | Status | Notes |
|-----------|--------|-------|
| Parallel/sequential annotations | **PASS** | All 6 phases annotated |
| Phase dependencies stated | **PASS** | Phases 4, 5 have dependency comments |
| Validation phase exists | **PASS** | Phase 6 with 3 steps (but minimal detail: M-03) |
| Follow-on work documented | **PASS** | 7 work items WI-01 through WI-07 |

---

## Evidence Sources

- Details file line positions verified via grep search (exact `### Step` matches)
- DI type inference behavior per C# specification (generic type inference for `AddSingleton<TService>(TService)`)
- Extension method namespace resolution per C# Language Specification §12.8.10.3
- Subagent research: `.copilot-tracking/research/subagents/2026-04-01/agent-framework-api-verification.md`
