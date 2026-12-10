# AI Usage

## Tools used

- Claude (Anthropic) to scaffold the initial implementation, tests, and docs from the
  exercise spec.
- JetBrains Rider / `dotnet` to build, run, and verify locally.

## Useful prompts / direction given

- Asked for a tenant-scoped workflow with an explicit trust boundary: risk decided from
  structured signals only, never from free-text evidence snippets.
- Asked for the approval gate to block high-risk actions and for an audit event on every
  attempt, including blocked and denied ones.
- While reviewing the role field in Claude Code, asked whether the approver's role was
  checked anywhere; it wasn't, so I had Claude Code add the check (see below).

## What the AI got wrong / what I changed manually

Every post-handoff change is logged, with before/after and how it was verified, in
`CHANGES.md`.

- **Gap in the scaffold: approvals didn't check the approver's role.** The approval gate
  accepted any non-empty `ApprovedBy` that differed from the requester, so
  `ApprovedBy: "anyone"` unblocked a high-risk action. I found this while reviewing how
  roles were used and had Claude Code fix it: an optional `ApproverRole` on the request and
  `Authorization.CanApprove`, which allows only `approver` and `compliance_officer` (admin is
  deliberately excluded to keep approving separate from operating). I added a test showing a
  missing, empty, `viewer` or `admin` approver role leaves the action blocked. Tests went
  from 16 to 20, all passing. Known limit, not fixed: the approver's role is still supplied
  by the caller; in production it would come from a verified identity.
- Moved the projects from .NET 8 to .NET 10 by hand (`net10.0` target frameworks, SDK pin in
  `global.json`), and had Claude Code update the README to match.
- **Flowcharts for onboarding.** I asked Claude Code to add Mermaid flowcharts
  (`docs/FLOWCHART.md`, linked from the README): a workflow run, how risk is decided, the
  approval gate, and a component map. Claude Code drew them from the code. I checked that they
  render. The first version used pastel fills that were hard to read in places, so I asked for
  a fix, and it now uses colored borders only. Documentation only, no behavior change.
- **Threat notes trimmed to Litera's format.** Litera asked for short notes, with bullets
  preferred. I had Claude Code rewrite `THREAT_NOTES.md` from paragraphs to short bullets
  (Risk / Mitigation / Production) for the same three threats. Claude Code also added two
  things I didn't ask for: the approver-role requirement, and a bullet that roles are
  caller-supplied. Documentation only, no behavior change.
- **Renamed `WorkflowRequest.UserId` to `RequestedBy` (my suggestion, made by Claude Code).**
  While reading `ApprovalGate`, I noticed that `UserId` sounds like a numeric or GUID
  identifier, which made it easy to overlook that the value is a free-text string that may
  need trimming before the separation-of-duties comparison. I asked for a clearer name, and
  Claude Code made the rename across the code and the README example (`RequestedBy` also
  matches `ApprovedBy`). That step was a rename only, with no behavior change; the follow-up
  below added the trim. All 20 tests passed at that point.
- **Trim consistency and the matching audit field (my request, made by Claude Code).** I then
  asked for three things. First, rename `AuditEvent.UserId` to `RequestedBy` so it matches the
  request. Second, trim the requester name in the separation-of-duties check, since the
  approver name was already trimmed and the requester name was not. Third, search every string
  comparison for trim mismatches. The search found one more mismatch:
  `Authorization.CanExecuteAction` did not trim the role while `CanApprove` did, so a padded
  `" approver "` passed one check and failed the other; it now trims. Claude Code also added tests for both
  fixes (20 to 26 tests). To check the tests are meaningful, Claude Code temporarily removed the
  two new trims and confirmed exactly the two matching tests failed, then restored them.
  Comparisons deliberately left strict and untrimmed: tenant ID and vendor ID matching in
  `InMemoryEvidenceStore`, where exact matching is the safer choice for tenant isolation.

## What I reviewed and can defend

- The trust boundary (why adversarial docs are excluded from trusted signals).
- The ordering of the gates: authorization → approval → action.
- Why unidentified vendors fail safe to high risk.
- The audit model and why blocked/denied attempts are still recorded.
- The approval checks: an approver is named, isn't the requester, and holds an approving
  role. Also why admin isn't an approver, and why a caller-supplied role is a known limit.
