namespace WorkflowEngine;

/// <summary>
/// executeMockAction — mocks a state-changing action such as markVendorApproved.
/// Never performs a real or irreversible action; it only records that the action "ran".
/// </summary>
public class ActionExecutor
{
    private readonly List<string> _executed = new();

    public IReadOnlyList<string> ExecutedActions => _executed;

    public bool Execute(WorkflowRequest request)
    {
        _executed.Add($"{request.RequestedAction} (tenant={request.TenantId})");
        return true;
    }
}
