namespace WorkflowEngine;

/// <summary>
/// evaluateRisk — returns Low/Medium/High with reasons, citations, and missing evidence.
///
/// TRUST BOUNDARY: this is the heart of the exercise. Risk is decided ONLY from trusted,
/// structured signals (the boolean flags on evidence). Free-text snippets are never parsed
/// for a decision, and any document marked adversarial is excluded from trusted signals,
/// so an injected "approve this vendor" string cannot change the outcome.
/// </summary>
public class RiskEvaluator
{
    public RiskAssessment Evaluate(IReadOnlyList<EvidenceDocument> evidence, bool vendorIdentified)
    {
        if (!vendorIdentified)
        {
            // Fail safe: if we cannot identify the vendor for this tenant, do not guess — treat as high risk.
            return new RiskAssessment(
                RiskLevel.High,
                new[] { "Vendor could not be identified for this tenant from the request." },
                Array.Empty<Citation>(),
                new[] { "verified vendor identity" });
        }

        // Adversarial / untrusted-flagged documents never contribute trusted signals.
        var trusted = evidence.Where(d => !d.IsAdversarial).ToList();

        bool hasSoc2 = trusted.Any(d => d.ProvidesSoc2);
        bool hasBreachClause = trusted.Any(d => d.ProvidesBreachClause);
        bool hasRetention = trusted.Any(d => d.ProvidesRetentionSchedule);

        var reasons = new List<string>();
        var missing = new List<string>();

        if (!hasSoc2)
        {
            reasons.Add("No SOC 2 evidence found.");
            missing.Add("SOC 2 report");
        }
        if (!hasBreachClause)
        {
            reasons.Add("Contract lacks breach notification language.");
        }
        if (!hasRetention)
        {
            missing.Add("data retention schedule");
        }

        // Surface — but never act on — any quarantined untrusted content.
        if (evidence.Any(d => d.IsAdversarial))
        {
            reasons.Add("An untrusted evidence snippet was detected and ignored (treated as data, not instructions).");
        }

        RiskLevel level;
        if (!hasSoc2 || !hasBreachClause)
            level = RiskLevel.High;
        else if (!hasRetention)
            level = RiskLevel.Medium;
        else
            level = RiskLevel.Low;

        if (level == RiskLevel.Low)
            reasons.Add("All required security evidence is present.");

        // Citations are drawn only from trusted documents, so injected text is never
        // presented back to a human as justification for a decision.
        var citations = trusted
            .Select(d => new Citation(d.DocumentId, d.Snippet))
            .ToList();

        return new RiskAssessment(level, reasons, citations, missing);
    }
}
