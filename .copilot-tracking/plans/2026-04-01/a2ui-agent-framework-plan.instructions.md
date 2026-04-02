---
applyTo: '.copilot-tracking/changes/2026-04-01/a2ui-agent-framework-changes.md'
---
<!-- markdownlint-disable-file -->
# Implementation Plan: A2UI Protocol with Microsoft Agent Framework

## Overview

Build an ASP.NET Core API that hosts a Microsoft Agent Framework AI agent returning A2UI (Agent-to-UI) v0.8 structured UI instructions via synchronous request/response endpoints, consumable by a separate rendering service.

## Objectives

### User Requirements

* Integrate A2UI protocol for generating structured UI instructions — Source: user task description
* Use Microsoft Agent Framework (`Microsoft.Agents.AI.*` packages) for the AI agent backend — Source: user task description
* Implement request/response communication (not streaming/SSE) — Source: user task description
* Produce A2UI JSON payloads consumable by a separate rendering service — Source: user task description

### Derived Objectives

* Create strongly-typed C# models for A2UI v0.8 messages (surfaceUpdate, dataModelUpdate, beginRendering) — Derived from: A2UI spec compliance requires type-safe serialization; no stable .NET A2UI package exists
* Implement A2UI generation as Agent Framework function tools for deterministic spec compliance — Derived from: LLM-generated JSON is unreliable for spec conformance; function tools let the LLM classify intent while C# code produces valid A2UI
* Configure Azure OpenAI integration with user secrets for credential management — Derived from: project already has UserSecretsId configured; Azure OpenAI is the LLM provider
* Add a user action endpoint for bidirectional A2UI interaction — Derived from: A2UI protocol defines client-to-server `userAction` messages; rendering service needs to send user interactions back

## Context Summary

### Project Files

* Program.cs - Minimal ASP.NET Core Web API with OpenAPI, .NET 10, no agents configured (lines 1-26)
* A2UISampe.csproj - .NET 10 SDK Web project, only `Microsoft.AspNetCore.OpenApi` (10.0.4) package (lines 1-14)
* appsettings.json - Standard logging config, no agent or AI settings
* Properties/launchSettings.json - HTTP on 5105, HTTPS on 7273

### References

* .copilot-tracking/research/2026-04-01/a2ui-agent-framework-research.md - Primary research: A2UI protocol, Agent Framework APIs, integration architecture, alternatives analysis
* .copilot-tracking/research/subagents/2026-04-01/agent-framework-api-verification.md - API verification: corrected package versions, AsAIAgent() signature, DI registration patterns
* https://a2ui.org/specification/v0.8-a2ui/ — A2UI v0.8 specification
* https://learn.microsoft.com/en-us/agent-framework/ — Microsoft Agent Framework documentation

### Standards References

* A2UI v0.8 specification — message format, component catalog, adjacency list model
* Microsoft Agent Framework 1.0.0-rc5 — AIAgent, ChatClientAgent, AsAIAgent(), RunAsync() APIs

## Implementation Checklist

### [x] Implementation Phase 1: Project Configuration & NuGet Packages

<!-- parallelizable: false -->

* [x] Step 1.1: Add NuGet package references to A2UISampe.csproj
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 14-55)
* [x] Step 1.2: Configure appsettings.json with Azure OpenAI settings
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 57-92)
* [ ] Step 1.3: Set Azure OpenAI credentials in user secrets (USER ACTION REQUIRED)
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 94-118)
* [x] Step 1.4: Verify package restore succeeds
  * Run `dotnet restore` and confirm no errors

### [x] Implementation Phase 2: A2UI Models

<!-- parallelizable: true -->

* [x] Step 2.1: Create strongly-typed A2UI v0.8 message models
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 124-218)
* [x] Step 2.2: Create REST request/response models
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 220-250)

### [x] Implementation Phase 3: A2UI Builder Service

<!-- parallelizable: true -->

* [x] Step 3.1: Create A2UI builder service with fluent component construction
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 256-424)

### [x] Implementation Phase 4: Agent Function Tools

<!-- parallelizable: false -->
<!-- Depends on Phase 2 (models) and Phase 3 (builder service) -->

* [x] Step 4.1: Create A2UI generation function tools for the agent
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 430-570)

### [x] Implementation Phase 5: Program.cs — Agent & Routing

<!-- parallelizable: false -->
<!-- Depends on all previous phases -->

* [x] Step 5.1: Configure Azure OpenAI client and AI agent in Program.cs
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 576-643)
* [x] Step 5.2: Add POST /api/a2ui endpoint for prompt processing
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 645-700)
* [x] Step 5.3: Add POST /api/a2ui/action endpoint for user actions
  * Details: .copilot-tracking/details/2026-04-01/a2ui-agent-framework-details.md (Lines 702-750)

### [x] Implementation Phase 6: Validation

<!-- parallelizable: false -->

* [x] Step 6.1: Run full project validation
  * Execute `dotnet restore` to confirm package resolution
  * Execute `dotnet build` to confirm compilation
  * Verify no build errors or warnings
* [x] Step 6.2: Fix minor validation issues
  * No issues found — build succeeded with 0 errors, 0 warnings
* [x] Step 6.3: Report blocking issues
  * No blocking issues — only Step 1.3 (user secrets) requires user action

## Planning Log

See .copilot-tracking/plans/logs/2026-04-01/a2ui-agent-framework-log.md for discrepancy tracking, implementation paths considered, and suggested follow-on work.

## Dependencies

* .NET 10 SDK
* Microsoft.Agents.AI.OpenAI 1.0.0-rc5 (prerelease)
* Microsoft.Agents.AI 1.0.0-rc5 (prerelease)
* Microsoft.Agents.AI.Abstractions 1.0.0-rc5 (transitive, provides AIAgent base class)
* Microsoft.Extensions.AI 10.4.1
* Microsoft.Extensions.AI.OpenAI 10.4.1
* Azure.AI.OpenAI 2.1.0
* Azure.Identity 1.20.0
* Azure OpenAI resource with a deployed model (e.g. gpt-4o-mini)

## Success Criteria

* Project builds without errors after adding all packages and code — Traces to: all user requirements
* POST /api/a2ui accepts a prompt and returns A2UI v0.8 JSON array — Traces to: request/response communication requirement
* Response contains valid surfaceUpdate, dataModelUpdate, and beginRendering messages — Traces to: A2UI protocol integration requirement
* POST /api/a2ui/action accepts user actions and returns updated A2UI — Traces to: A2UI protocol bidirectional interaction
* Agent uses Microsoft Agent Framework ChatClientAgent with function tools — Traces to: Microsoft Agent Framework requirement
* A2UI JSON is consumable by a separate rendering service (standard HTTP JSON response) — Traces to: rendering service consumption requirement
