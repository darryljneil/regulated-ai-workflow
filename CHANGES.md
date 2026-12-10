# Change log (post-handoff)

Every change made to this repo after the Claude-chat scaffold was handed off, so each one
can be explained and defended. Covers **every file except `CLAUDE.md` and `AI_USAGE.md`**,
and includes property/config changes (`.csproj`, `.sln`, `global.json`, `.gitignore`,
package versions, target frameworks, build settings), not just code.

**Rules for this log**
- One entry per change, added at the time the change is made (not reconstructed later).
- Each entry says: file(s), what changed (before → after for properties), why, and how it
  was verified. Note who made it: **Darryl** (by hand) or **Claude Code** (AI-assisted).
- Files are compared against the baseline below; if a hash no longer matches and there is no
  entry here, the log is incomplete and that is a bug.

## Baseline (2026-12-08, before any changes)

Short SHA-256 · bytes · path. Taken before running `dotnet test` or editing anything.
Build output (`bin/`, `obj/`) excluded.

| SHA-256 (12) | Bytes | File |
|---|---:|---|
| f1fd307867dc | 29 | .gitignore |
| 33bfc370d47f | 108 | global.json |
| c3d30e4ea021 | 1510 | RegulatedAiWorkflow.sln |
| 5ffc9dbb3867 | 2549 | README.md |
| 50c6e46152f7 | 2004 | PRODUCTION_NOTES.md |
| b1c5f7a531d4 | 1573 | THREAT_NOTES.md |
| 7edfe33fb14b | 338 | src/WorkflowEngine/WorkflowEngine.csproj |
| 8f65c1095308 | 3120 | src/WorkflowEngine/Models.cs |
| 3bdad9c351c4 | 3178 | src/WorkflowEngine/Program.cs |
| fb64a86830eb | 4518 | src/WorkflowEngine/WorkflowOrchestrator.cs |
| 6b61dc25c38f | 3369 | src/WorkflowEngine/Data/InMemoryEvidenceStore.cs |
| 4d4c566d39d8 | 542 | src/WorkflowEngine/Services/ActionExecutor.cs |
| f8d45a0ba40e | 1212 | src/WorkflowEngine/Services/ApprovalGate.cs |
| 477aab742707 | 1093 | src/WorkflowEngine/Services/AuditLog.cs |
| 5683a13d1b92 | 641 | src/WorkflowEngine/Services/Authorization.cs |
| c7b5ffd51e99 | 641 | src/WorkflowEngine/Services/EvidenceSearch.cs |
| 438ada5cad82 | 2821 | src/WorkflowEngine/Services/RiskEvaluator.cs |
| ba9865f912e9 | 759 | tests/WorkflowEngine.Tests/WorkflowEngine.Tests.csproj |
| 962eb1c2491c | 678 | tests/WorkflowEngine.Tests/TestHarness.cs |
| 51bd5406722d | 2051 | tests/WorkflowEngine.Tests/ApprovalGateTests.cs |
| 99fc5a3e3a4c | 1539 | tests/WorkflowEngine.Tests/AuditEventTests.cs |
| 725c55fc62d5 | 989 | tests/WorkflowEngine.Tests/AuthorizationTests.cs |
| 691830194246 | 1697 | tests/WorkflowEngine.Tests/PromptInjectionTests.cs |
| 390c1587e85f | 1416 | tests/WorkflowEngine.Tests/TenantIsolationTests.cs |

Rider's `.idea/` folder exists locally but is git-ignored and managed by the IDE, so it is
not tracked here unless we change it on purpose.

**Already in place at baseline: .NET 8 → .NET 10.** The scaffold was written for .NET 8, but
at baseline both `.csproj` files have `<TargetFramework>net10.0</TargetFramework>` and
`global.json` pins SDK `10.0.0` (`rollForward: latestMajor`, `allowPrerelease: true`).
**Darryl made this change** by hand, before this log existed, so it is listed here, not as a
numbered row. The machine has SDKs 9.0.320 and 10.0.403.

## Changes

| # | Date | File(s) | Change (before → after) | Why | Verified by | Made by |
|---|---|---|---|---|---|---|
| 1 | 2026-12-08 | CHANGES.md (new) | Added this log and the baseline above | Track every change after handoff | n/a | Claude Code |
| 2 | 2026-12-08 | README.md | ".NET 8" → ".NET 10"; added a Requirements section (SDK, `global.json` roll-forward) and a note about the 8 → 10 move | README didn't match the `net10.0` projects | Checked against both `.csproj` files and `global.json` | Claude Code (asked by Darryl) |
| 3 | 2026-12-08 | src/WorkflowEngine/Models.cs; Services/Authorization.cs; Services/ApprovalGate.cs; Program.cs; tests/…/ApprovalGateTests.cs; tests/…/AuthorizationTests.cs | **Approver-role check.** `WorkflowRequest` gains optional `ApproverRole`. New `Authorization.CanApprove` (roles: `approver`, `compliance_officer`; admin deliberately excluded). `ApprovalGate` now also blocks a high-risk action when the approver's role isn't an approving role (before: any non-empty `ApprovedBy` that differed from the requester counted). Updated the three call sites that supply an approval to pass `ApproverRole: "compliance_officer"`; added a test theory (null / "" / viewer / admin → stays blocked) | Before this, `ApprovedBy: "anyone"` unblocked a high-risk action. Known limit: `ApproverRole` is still caller-supplied; in production it would come from a verified identity, not the request body | `dotnet test`: 20/20 pass (was 16); `dotnet run` scenario 2 still executes | Claude Code (asked by Darryl) |
| 4 | 2026-12-09 | docs/FLOWCHART.md (new); README.md | Added Mermaid flowcharts: one workflow run, how risk is decided, the approval gate, and a component map. README gains a two-line pointer to the new file | Help new people ramp up on the project | Diagrams written from `WorkflowOrchestrator`, `RiskEvaluator`, `ApprovalGate`, `Authorization`, `AuditLog` and `InMemoryEvidenceStore` as they stand. Rendering confirmed by Darryl | Claude Code (asked by Darryl) |
| 5 | 2026-12-09 | docs/FLOWCHART.md | Node colors: pastel `fill` + `color:#000` → border-only colors (`stroke`, 2-3px; audit nodes dashed), no fill or text color set | Darryl found some text hard to read; fixed text colors are ignored by some renderers, so theme text landed on pastel fills | Rendering re-checked by Darryl | Claude Code (asked by Darryl) |
| 6 | 2026-12-09 | global.json | `sdk.version` `10.0.0` → `10.0.100`; `rollForward` `latestMajor` → `latestFeature`; `allowPrerelease` `true` → `false` (file 108 → 113 bytes) | Darryl: pin the build to the initial codebase's configuration, as a pipeline would want. Any later widening is a team/management decision. `latestFeature` accepts newer 10.0.x SDKs but never a newer major or minor; no preview SDKs | `dotnet --version` resolves to 10.0.403 under the new file. Full `dotnet test` not re-run for this entry | **Darryl** (by hand) |
| 7 | 2026-12-09 | README.md | Requirements section: `10.0.0` / `latestMajor` / `allowPrerelease: true` description → `10.0.100` / `latestFeature` / `allowPrerelease: false` | README described the old `global.json` values after entry 6 | Compared against the current `global.json` | Claude Code |
| 8 | 2026-12-09 | THREAT_NOTES.md | Rewrote the three threats from paragraphs to short bullets (Risk / Mitigation / Production). Content kept, plus two additions: the approver-role requirement (from entry 3) and a "known limit" bullet that roles are caller-supplied. Also says audit details never carry raw snippet text | Litera's instruction for these notes: "Keep these short. Bullet points are preferred." | Each bullet checked against `RiskEvaluator`, `InMemoryEvidenceStore`, `ApprovalGate`, `Authorization` and `AuditLog` | Claude Code (asked by Darryl) |
| 9 | 2026-12-09 | .gitignore | Appended a trailing newline (52 → 53 bytes) | File ended without a newline; tidy before first commit | `od -c` shows the file now ends in `\n` | Claude Code (asked by Darryl) |
| 10 | 2026-12-09 | src/WorkflowEngine/Models.cs; Services/ApprovalGate.cs; Services/AuditLog.cs; WorkflowOrchestrator.cs; README.md | **Rename `WorkflowRequest.UserId` → `RequestedBy`.** Updated the four code references (the separation-of-duties comparison in `ApprovalGate`, the audit write, and the required-field check, whose message changed from "userId is required." to "requestedBy is required.") and the README example. `AuditEvent.UserId` is unchanged | Darryl: `UserId` reads like a non-string identifier, which made it easy to overlook that the value is free text and needs trimming before comparison. `RequestedBy` also mirrors `ApprovedBy` | `dotnet test`: 20/20 pass; `dotnet run` still prints all scenarios; search finds no remaining `request.UserId` | Claude Code (suggested by Darryl) |
| 11 | 2026-12-09 | src/WorkflowEngine/Models.cs; Services/AuditLog.cs; Services/ApprovalGate.cs; Services/Authorization.cs; tests/…/ApprovalGateTests.cs; tests/…/AuthorizationTests.cs | **Rename `AuditEvent.UserId` → `RequestedBy`** (matches entry 10). **Trim the requester name** in the separation-of-duties comparison (`request.RequestedBy` → `request.RequestedBy.Trim()`; the approver name was already trimmed). **`Authorization.CanExecuteAction` now trims the role** (`ActionRoles.Contains(role)` → `ActionRoles.Contains(role.Trim())`) to match `CanApprove`; before, a padded `" approver "` was accepted by `CanApprove` but rejected by `CanExecuteAction`. Also restored a missing space after a comma in `ApprovalGate.cs` left by entry 10. Added two test theories (padded and differently cased requester/approver names; padded and differently cased roles). **Reviewed and left unchanged on purpose:** tenant ID and vendor ID equality in `InMemoryEvidenceStore` stay exact, case-sensitive and untrimmed, because loosening them would weaken tenant isolation; alias matching already lowercases the question | Darryl: a string comparison where one side is trimmed and the other is not is an easy bug to miss; the search covered every `==`, `Equals`, `Contains`, `Trim` and `IsNullOrWhiteSpace` use under `src/` | `dotnet test`: 26/26 pass (was 20). Temporary mutation check: removing the two new trims made exactly the two matching new tests fail; trims restored from backups and the suite re-run at 26/26. Audit events now store the requester name as supplied (untrimmed); only the comparison trims | Claude Code (requested by Darryl) |
