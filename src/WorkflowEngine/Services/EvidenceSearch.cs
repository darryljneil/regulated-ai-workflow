namespace WorkflowEngine;

/// <summary>
/// searchEvidence — returns tenant-scoped source snippets. Thin seam over the store so
/// retrieval stays separate from risk evaluation and from action execution.
/// </summary>
public class EvidenceSearch
{
    private readonly InMemoryEvidenceStore _store;

    public EvidenceSearch(InMemoryEvidenceStore store) => _store = store;

    public IReadOnlyList<EvidenceDocument> Search(string tenantId, string vendorId) =>
        _store.SearchEvidence(tenantId, vendorId);

    public Vendor? ResolveVendor(string tenantId, string question) =>
        _store.ResolveVendor(tenantId, question);
}
