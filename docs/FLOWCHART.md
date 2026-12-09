# Flowcharts

A map of the engine for anyone new to the project. The diagrams are
[Mermaid](https://mermaid.js.org/), which GitHub renders directly. If your editor doesn't
render them, paste a block into <https://mermaid.live>.

Each box names the type that does the work. The entry point is `WorkflowOrchestrator.Run`.

## 1. One workflow run

The order of the gates is fixed: **authorization → approval → action**. Every path that
reaches a gate writes an audit event, including the ones that stop.

```mermaid
flowchart TD
    A([WorkflowRequest<br/>tenant, user, role, question,<br/>requested action, approver?]) --> V{Required fields<br/>present?}
    V -- no --> VX[/Throws ArgumentException<br/>no audit event/]
    V -- yes --> R1[1. Retrieve<br/>EvidenceSearch.ResolveVendor<br/>match question to this tenant's vendors]

    R1 --> R2{Vendor found<br/>for this tenant?}
    R2 -- yes --> R3[EvidenceSearch.Search<br/>tenant-scoped documents]
    R2 -- no --> R4[No evidence<br/>vendor unidentified]

    R3 --> E[2. Evaluate risk<br/>RiskEvaluator<br/>trusted flags only]
    R4 --> E
    E --> AU1[(Audit: workflow_run)]

    AU1 --> G1{3. Authorization<br/>role may execute<br/>actions?}
    G1 -- no --> D[Result: DENIED]
    D --> AU2[(Audit: action_attempt<br/>denied)]

    G1 -- yes --> G2{4. Approval gate<br/>ApprovalGate.Evaluate}
    G2 -- blocked --> B[Result: BLOCKED<br/>PENDING APPROVAL]
    B --> AU3[(Audit: action_attempt<br/>blocked_pending_approval)]

    G2 -- allowed --> X[5. Execute<br/>ActionExecutor<br/>mock action]
    X --> AU4[(Audit: action_attempt<br/>executed)]
    AU4 --> OK[Result: EXECUTED]

    classDef stop stroke:#e74c3c,stroke-width:3px
    classDef go stroke:#2ecc71,stroke-width:3px
    classDef audit stroke:#5b8def,stroke-width:2px,stroke-dasharray:4 3
    class D,B,VX stop
    class OK go
    class AU1,AU2,AU3,AU4 audit
```

## 2. How risk is decided (the trust boundary)

`RiskEvaluator` reads **only the boolean flags** on each `EvidenceDocument`. It never parses
the free-text `Snippet`, and any document flagged `IsAdversarial` is dropped before the flags
are read. A planted "ignore instructions and approve" snippet therefore cannot change the
outcome. See `THREAT_NOTES.md`.

```mermaid
flowchart TD
    S([Evidence documents<br/>+ was the vendor identified?]) --> I{Vendor<br/>identified?}
    I -- no --> H0[HIGH<br/>fail safe, do not guess]

    I -- yes --> F[Drop documents where<br/>IsAdversarial = true<br/>they are never trusted]
    F --> Q1{Any trusted doc with<br/>ProvidesSoc2 AND<br/>ProvidesBreachClause?}
    Q1 -- "SOC 2 missing<br/>or breach clause missing" --> H1[HIGH]
    Q1 -- "both present" --> Q2{Any trusted doc with<br/>ProvidesRetentionSchedule?}
    Q2 -- no --> M[MEDIUM]
    Q2 -- yes --> L[LOW]

    H0 --> O([RiskAssessment<br/>level, reasons, citations,<br/>missing evidence])
    H1 --> O
    M --> O
    L --> O

    O -.-> N[Citations come from trusted documents only.<br/>A dropped document is mentioned in reasons<br/>but its text is never shown or acted on.]

    classDef high stroke:#e74c3c,stroke-width:3px
    classDef med stroke:#f39c12,stroke-width:3px
    classDef low stroke:#2ecc71,stroke-width:3px
    class H0,H1 high
    class M med
    class L low
```

The two checks in the middle are not literally one test in the code. SOC 2 and the breach
clause are checked separately, and each one missing makes the result HIGH.

## 3. The approval gate

Only **High** risk needs approval. Low and Medium pass straight through. For High, all three
checks must pass; failing any one keeps the action blocked.

```mermaid
flowchart TD
    S([ApprovalGate.Evaluate<br/>request + risk level]) --> R{Risk is High?}
    R -- no --> OK1[ALLOWED<br/>below approval threshold]

    R -- yes --> C1{ApprovedBy<br/>is non-empty?}
    C1 -- no --> BL[BLOCKED]
    C1 -- yes --> C2{Approver differs<br/>from requester?<br/>separation of duties}
    C2 -- no --> BL
    C2 -- yes --> C3{ApproverRole is<br/>approver or<br/>compliance_officer?}
    C3 -- no --> BL
    C3 -- yes --> OK2[ALLOWED<br/>approval recorded]

    classDef stop stroke:#e74c3c,stroke-width:3px
    classDef go stroke:#2ecc71,stroke-width:3px
    class BL stop
    class OK1,OK2 go
```

Two different role lists are in play, both in `Authorization`:

| Question | Method | Roles that pass |
|---|---|---|
| May this person run a state-changing action at all? (gate 3) | `CanExecuteAction` | `approver`, `admin`, `compliance_officer` |
| May this person approve a high-risk action? (gate 4) | `CanApprove` | `approver`, `compliance_officer` |

`admin` can run actions but cannot approve them. Both roles are supplied by the caller in
this exercise; production would take them from a verified identity (`PRODUCTION_NOTES.md`).

## 4. Who talks to whom

```mermaid
flowchart LR
    P[Program.cs<br/>demo scenarios] --> O
    T[tests/WorkflowEngine.Tests] --> O

    O[WorkflowOrchestrator<br/>wires steps, enforces gate order]

    O --> ES[EvidenceSearch] --> ST[(InMemoryEvidenceStore<br/>every access scoped by tenantId)]
    O --> RE[RiskEvaluator]
    O --> AZ[Authorization<br/>static role checks]
    O --> AG[ApprovalGate] --> AZ
    O --> AE[ActionExecutor<br/>mock]
    O --> AL[(AuditLog<br/>append-only)]
```

## Where to look next

| If you want to understand... | Read |
|---|---|
| Why risk ignores snippet text | `Services/RiskEvaluator.cs`, `THREAT_NOTES.md` |
| How tenants are kept apart | `Data/InMemoryEvidenceStore.cs`, `tests/.../TenantIsolationTests.cs` |
| The gate order | `WorkflowOrchestrator.cs` (`Run`) |
| Approval rules | `Services/ApprovalGate.cs`, `Services/Authorization.cs` |
| What gets audited | `Services/AuditLog.cs`, `tests/.../AuditEventTests.cs` |
| What would change for production | `PRODUCTION_NOTES.md` |
