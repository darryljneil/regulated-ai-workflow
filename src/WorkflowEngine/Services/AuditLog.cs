namespace WorkflowEngine;

/// <summary>
/// writeAuditEvent — append-only record of every workflow run and action attempt.
/// Safe logging: we store controlled, structured fields and never dump untrusted snippet
/// text verbatim, so an injected payload can't ride into logs as if it were trusted.
/// </summary>
public class AuditLog
{
    private readonly List<AuditEvent> _events = new();

    public IReadOnlyList<AuditEvent> Events => _events;

    public AuditEvent Write(
        WorkflowRequest request,
        string eventType,
        RiskLevel risk,
        ActionStatus status,
        string detail)
    {
        var evt = new AuditEvent(
            Id: Guid.NewGuid().ToString("n"),
            Timestamp: DateTimeOffset.UtcNow,
            TenantId: request.TenantId,
            RequestedBy: request.RequestedBy,
            Role: request.Role,
            EventType: eventType,
            RequestedAction: request.RequestedAction,
            RiskLevel: risk,
            ActionStatus: status,
            Detail: detail);

        _events.Add(evt);
        return evt;
    }
}
