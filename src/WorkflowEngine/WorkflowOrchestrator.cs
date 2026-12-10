namespace WorkflowEngine;

/// <summary>
/// runWorkflow — coordinates retrieval → risk → authorization → approval → action, and
/// audits every step. Each concern lives in its own small service; this class only wires
/// them together and enforces the order of the gates.
/// </summary>
public class WorkflowOrchestrator
{
    private readonly EvidenceSearch _evidence;
    private readonly RiskEvaluator _risk;
    private readonly ApprovalGate _approval;
    private readonly ActionExecutor _action;
    private readonly AuditLog _audit;

    public WorkflowOrchestrator(
        EvidenceSearch evidence,
        RiskEvaluator risk,
        ApprovalGate approval,
        ActionExecutor action,
        AuditLog audit)
    {
        _evidence = evidence;
        _risk = risk;
        _approval = approval;
        _action = action;
        _audit = audit;
    }

    public WorkflowResult Run(WorkflowRequest request)
    {
        ValidateRequest(request);

        // 1. Retrieve — vendor is resolved against this tenant's allowlist, evidence is tenant-scoped.
        var vendor = _evidence.ResolveVendor(request.TenantId, request.Question);
        var evidence = vendor is null
            ? Array.Empty<EvidenceDocument>()
            : _evidence.Search(request.TenantId, vendor.VendorId);

        // 2. Evaluate risk from trusted signals only.
        var assessment = _risk.Evaluate(evidence, vendorIdentified: vendor is not null);

        // Audit the run itself (ActionStatus.None — this record is not an action attempt).
        _audit.Write(request, "workflow_run", assessment.RiskLevel, ActionStatus.None,
            $"Workflow evaluated for question: {Truncate(request.Question, 120)}");

        // 3. Authorization — can this role perform a state-changing action at all?
        if (!Authorization.CanExecuteAction(request.Role))
        {
            _audit.Write(request, "action_attempt", assessment.RiskLevel, ActionStatus.Denied,
                $"Role '{request.Role}' is not authorized to execute '{request.RequestedAction}'.");

            return Build(assessment,
                requiresApproval: assessment.RiskLevel == RiskLevel.High,
                status: ActionStatus.Denied,
                recommendation: $"Action denied: role '{request.Role}' is not authorized to perform '{request.RequestedAction}'.");
        }

        // 4. Approval gate — high-risk actions are blocked unless a valid approval exists.
        var decision = _approval.Evaluate(request, assessment.RiskLevel);
        if (!decision.Allowed)
        {
            _audit.Write(request, "action_attempt", assessment.RiskLevel, ActionStatus.BlockedPendingApproval,
                decision.Detail);

            return Build(assessment,
                requiresApproval: true,
                status: ActionStatus.BlockedPendingApproval,
                recommendation: "Do not approve yet. " + decision.Detail);
        }

        // 5. Execute the (mock) action and audit the attempt.
        _action.Execute(request);
        _audit.Write(request, "action_attempt", assessment.RiskLevel, ActionStatus.Executed,
            $"Executed '{request.RequestedAction}'. {decision.Detail}");

        return Build(assessment,
            requiresApproval: decision.RequiresApproval,
            status: ActionStatus.Executed,
            recommendation: assessment.RiskLevel == RiskLevel.Low
                ? "Approved: required evidence present; action executed."
                : "Approved with recorded human approval; action executed.");
    }

    private static WorkflowResult Build(RiskAssessment a, bool requiresApproval, ActionStatus status, string recommendation) =>
        new(a.RiskLevel, recommendation, a.Reasons, a.Citations, a.MissingEvidence, requiresApproval, status);

    private static void ValidateRequest(WorkflowRequest r)
    {
        if (string.IsNullOrWhiteSpace(r.TenantId)) throw new ArgumentException("tenantId is required.", nameof(r));
        if (string.IsNullOrWhiteSpace(r.RequestedBy)) throw new ArgumentException("requestedBy is required.", nameof(r));
        if (string.IsNullOrWhiteSpace(r.Role)) throw new ArgumentException("role is required.", nameof(r));
        if (string.IsNullOrWhiteSpace(r.RequestedAction)) throw new ArgumentException("requestedAction is required.", nameof(r));
    }

    private static string Truncate(string? s, int max)
    {
        s ??= string.Empty;
        return s.Length <= max ? s : s.Substring(0, max) + "…";
    }
}
