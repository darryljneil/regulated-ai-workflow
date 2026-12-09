# Production Notes

How this slice would harden into a real service.

## Auth & authorization
- Replace the simple role field with real authn (OIDC/JWT) and a policy-based authz layer.
- Enforce separation of duties server-side: requester ≠ approver, and approver must hold an
  approver role. Record approver identity, method, and timestamp.

## Tenant isolation
- Carry `tenantId` as a first-class, server-derived claim (never client-supplied for data access).
- Enforce isolation at the data layer: row-level security or per-tenant schemas/keys, plus a
  default-deny query filter so a missing tenant predicate fails closed.

## Audit storage
- Append-only, tamper-evident store (WORM bucket or hash-chained events). No deletes/updates.
- Separate the audit path from the business DB; make audit writes part of the same transaction
  as the decision so a decision can never happen without its record.
- Safe logging: never log raw untrusted evidence text; redact/structure before persisting.

## Observability
- Correlation/trace id per workflow run across all steps.
- Metrics: risk distribution, block/approve/deny rates, approval latency, injection hits.
- Alerts on spikes in high-risk approvals or unauthorized attempts.

## Retries & idempotency
- Actions (e.g. markVendorApproved) must be idempotent: client sends an idempotency key; the
  server records it and returns the original result on retry instead of acting twice.
- Durable key store with a unique constraint; insert-first so a concurrent retry collides and
  loses rather than double-executing. TTL the keys.

## Rate limiting & abuse
- Per-tenant and per-user rate limits on action attempts; backpressure on the risk/LLM path.

## Legal / compliance
- Map risk rules to the actual control framework (e.g. SOC 2, breach-notification obligations).
- Retain audit for the mandated period; support export for auditors and data-subject requests.
- Human-in-the-loop required for high-risk actions is a compliance control, not just UX.
