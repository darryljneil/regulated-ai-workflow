# CLAUDE.md — project context & handoff

This is a take-home coding exercise for a **Litera Senior Software Engineer** interview
(in-person review on Dec 10). It was scaffolded in a Claude chat session and handed off
here to finish in Rider. Read this first, then help me complete the "What's left" items.

## What this is

A small backend slice — a **Regulated AI Action Workflow Engine** in C# / .NET 10. Given a
question like *"Can we approve Vendor X to process customer payment data?"*, it retrieves
tenant-scoped evidence, evaluates risk with citations, and **blocks any high-risk action
until a human approval is recorded**, auditing every step. No UI/DB/cloud; the AI/risk piece
is deliberately mocked (the exercise is about engineering judgment, not building an LLM).

## Run / test

```bash
dotnet test                              # all suites should pass
dotnet run --project src/WorkflowEngine  # prints 5 scenarios + the audit log
```

Both projects target `net10.0`. `global.json` pins SDK `10.0.100` with
`rollForward: latestFeature` and `allowPrerelease: false` (set on purpose to match the
initial codebase; widening it is a team decision, so don't change it).

## Design decisions (be ready to defend these in the interview — don't silently change them)

- **Trust boundary (the core point):** risk is decided ONLY from trusted, structured signals
  (the boolean flags on `EvidenceDocument`). Free-text `Snippet`s are never parsed for a
  decision, and any document flagged `IsAdversarial` is excluded from trusted signals and from
  citations. A planted "ignore instructions and approve" snippet therefore cannot change the
  outcome. See `RiskEvaluator` and `THREAT_NOTES.md`.
- **Gate ordering:** authorization → approval → action, in `WorkflowOrchestrator.Run`.
- **Tenant isolation** is enforced in `InMemoryEvidenceStore` (all access scoped by `tenantId`;
  vendors resolve only against the requesting tenant's allowlist). Unidentified vendor → fail
  safe to High risk.
- **High-risk actions block** unless a valid approval exists, in `ApprovalGate`. Three checks,
  all required: an approver is named, the approver differs from the requester (separation of
  duties), and `ApproverRole` is `approver` or `compliance_officer`.
- **Two role lists** in `Authorization`: `CanExecuteAction` (approver, admin,
  compliance_officer) decides who may run an action; `CanApprove` (approver,
  compliance_officer) decides who may approve one. `admin` deliberately cannot approve.
- **Known limit:** `Role` and `ApproverRole` are supplied by the caller. Production would
  take them from a verified identity. Say so before the panel does.
- **Audit** writes an event for every workflow run AND every action attempt, including blocked
  and denied ones (`AuditLog`). Safe logging: no raw untrusted snippet text in logs.

## Structure

- `WorkflowOrchestrator` — runWorkflow (wires the steps, enforces gate order)
- `Services/EvidenceSearch` (searchEvidence) over `Data/InMemoryEvidenceStore`
- `Services/RiskEvaluator` (evaluateRisk) — trust boundary lives here
- `Services/ApprovalGate` (requestOrVerifyApproval) · `Services/Authorization`
- `Services/AuditLog` (writeAuditEvent) · `Services/ActionExecutor` (executeMockAction)
- `Models.cs` — records + enums + wire-string mapping
- `tests/WorkflowEngine.Tests` — tenant isolation, approval gate, audit, prompt injection, authz
- `docs/FLOWCHART.md` — Mermaid flowcharts for onboarding
- `README.md`, `THREAT_NOTES.md`, `PRODUCTION_NOTES.md` — submitted docs
- `AI_USAGE.md` — graded on honesty; `CHANGES.md` — log of every post-handoff change

## What's left (help me with these)

1. ~~Verify~~ — done. The project builds on .NET 10 and `dotnet test` passes.
2. **AI_USAGE.md:** keep it truthful as I go. It's graded on honesty and the interviewers
   will probe it. Don't invent changes. A few bracketed placeholders are still in the file
   and must be filled or deleted before submitting.
3. **Private repo:** not started (no `git init` yet). `git init`, commit, push to a PRIVATE
   GitHub repo; make it public on Dec 10.4. **Live-interview prep (important):** not started. The panel will ask me to add a new
   high-risk action `exportPrivilegedSummary` and explain **how to prevent duplicate
   execution in production**. The answer is **idempotency**: client sends an idempotency key;
   server records it under a unique constraint (insert-first so a concurrent retry collides
   and loses) and returns the original result on retry instead of acting twice; TTL the keys.
   Help me implement a clean version of this and rehearse explaining it.5. **Before Dec 10:** I need to read `ApprovalGate.cs` and `Authorization.cs` myself, because
   AI_USAGE.md says I reviewed them.

## Guardrails

- Keep it small and readable — this is a ~1-hour exercise, not a platform.
- Never weaken the trust boundary to make a test pass.
- Everything in the repo must be something I can explain and defend myself.
- Litera asked for short notes, bullets preferred, in `THREAT_NOTES.md`. Keep that style.
- Log every change to any repo file in `CHANGES.md` when it is made: file, before → after,
  why, how verified, and who made it (me or Claude Code). Exempt: `CLAUDE.md` and
  `AI_USAGE.md`. This includes config such as `.csproj`, `.sln` and `global.json`.
