namespace Community.Salto.Sync.Core.Reports;

public enum SyncActionOutcome
{
    Created,
    Updated,
    Skipped,
    Failed,
    Conflict,
}

public sealed class SyncEntryDetail
{
    public Guid? EntraObjectId { get; init; }

    public string? SaltoKey { get; init; }

    public SyncActionOutcome Outcome { get; init; }

    public string? FieldPath { get; init; }

    public string? Message { get; init; }

    public string? OldValue { get; init; }

    public string? NewValue { get; init; }
}

public sealed class SyncReport
{
    public Guid RunId { get; init; } = Guid.NewGuid();

    public bool DryRun { get; init; }

    public int Created { get; private set; }

    public int Updated { get; private set; }

    public int Skipped { get; private set; }

    public int Failed { get; private set; }

    public int Conflicts { get; private set; }

    public IList<string> UnlinkedSaltoUsers { get; } = new List<string>();

    public IList<SyncEntryDetail> Details { get; } = new List<SyncEntryDetail>();

    public string Summary =>
        $"Run {RunId:N}: created={Created} updated={Updated} skipped={Skipped} failed={Failed} conflicts={Conflicts} dryRun={DryRun}";

    public void Add(SyncEntryDetail detail)
    {
        Details.Add(detail);
        switch (detail.Outcome)
        {
            case SyncActionOutcome.Created: Created++; break;
            case SyncActionOutcome.Updated: Updated++; break;
            case SyncActionOutcome.Skipped: Skipped++; break;
            case SyncActionOutcome.Failed: Failed++; break;
            case SyncActionOutcome.Conflict: Conflicts++; break;
        }
    }
}