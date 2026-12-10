namespace WorkflowEngine;

/// <summary>
/// Minimal role-based authorization. A simple role field is enough for this exercise;
/// in production this becomes a real authz provider (see PRODUCTION_NOTES.md).
/// </summary>
public static class Authorization
{
    private static readonly HashSet<string> ActionRoles =
        new(StringComparer.OrdinalIgnoreCase) { "approver", "admin", "compliance_officer" };

    // Roles allowed to sign off a high-risk action. Kept separate from ActionRoles so the two
    // policies can diverge; admin is deliberately not an implicit approver.
    private static readonly HashSet<string> ApprovalRoles =
        new(StringComparer.OrdinalIgnoreCase) { "approver", "compliance_officer" };

    /// <summary>True if the role is permitted to execute a state-changing action at all.</summary>
    public static bool CanExecuteAction(string role) =>
        !string.IsNullOrWhiteSpace(role) && ActionRoles.Contains(role.Trim());

    /// <summary>True if the role is permitted to approve a high-risk action.</summary>
    public static bool CanApprove(string? role) =>
        !string.IsNullOrWhiteSpace(role) && ApprovalRoles.Contains(role.Trim());
}
