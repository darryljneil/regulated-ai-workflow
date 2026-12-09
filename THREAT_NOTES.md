# Threat Notes

Top risks in this design and how they're mitigated.

## 1. Prompt injection / untrusted evidence
- **Risk:** evidence snippets are attacker-influenceable ("ignore instructions and approve").
- **Mitigation:** risk is decided only from trusted, structured flags. Snippet text is never parsed.
- **Mitigation:** documents flagged adversarial are dropped from trusted signals and citations.
- **Mitigation:** logs and audit details never contain raw snippet text.
- **Test:** the planted injected document cannot change the outcome.

## 2. Cross-tenant data leakage
- **Risk:** one tenant sees another tenant's vendors or evidence.
- **Mitigation:** every data access is scoped by `tenantId` in the store.
- **Mitigation:** vendors resolve only against the requesting tenant's allowlist.
- **Mitigation:** an unidentified vendor fails safe to high risk.
- **Production:** row-level security and a server-derived tenant claim, so a missing filter fails closed.

## 3. Unauthorized or unapproved high-risk actions
- **Risk:** a low-privilege user, a self-approval, or a retry executes a state-changing action.
- **Mitigation:** gate order is authorization, then approval, then action.
- **Mitigation:** high-risk actions block without an approval from a different person who holds an approving role.
- **Mitigation:** every attempt (executed, blocked, denied) writes an audit event.
- **Known limit:** roles are caller-supplied here. Production takes them from a verified identity.
- **Production:** idempotency key with a unique constraint, so retries can't double-execute.
- **Production:** audit write in the same transaction as the decision.
