namespace WorkflowEngine;

/// <summary>
/// requestOrVerifyApproval — blocks high-risk actions unless a valid human approval exists.
/// Only High risk requires approval in this slice; the threshold is deliberately simple
/// and would be policy-driven in production.
/// </summary>
public class ApprovalGate
{
    public record Decision(bool Allowed, bool RequiresApproval, string Detail);

    public Decision Evaluate(WorkflowRequest request, RiskLevel risk)
    {
        if (risk != RiskLevel.High)
            return new Decision(Allowed: true, RequiresApproval: false, "Risk is below the approval threshold.");

        var approver = request.ApprovedBy?.Trim();

        if (string.IsNullOrEmpty(approver))
            return new Decision(false, true, "High-risk action requires a recorded human approval.");

        // Separation of duties: the approver must not be the same person who requested the action.
        if (string.Equals(approver, request.RequestedBy.Trim(), StringComparison.OrdinalIgnoreCase))
            return new Decision(false, true, "Approver must differ from the requester (separation of duties).");

        // The approver must hold an approving role; any non-empty name is not enough.
        if (!Authorization.CanApprove(request.ApproverRole))
            return new Decision(false, true, "Approver does not hold a role permitted to approve high-risk actions.");

        return new Decision(true, true, $"Approval recorded by '{approver}' ({request.ApproverRole!.Trim()}).");
    }
}
