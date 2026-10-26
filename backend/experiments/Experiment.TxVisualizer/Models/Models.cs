namespace Experiment.TxVisualizer.Models;

public enum TxState { Idle, InTransaction, Failed }

public enum StepStatus { Pending, Executed, Blocked, Error }

// One statement in the shared timeline. Mutable because a Blocked step
// later flips to Executed/Error once the other session releases its lock.
public class TimelineEntry
{
    public required DateTime At { get; init; }
    public required string Session { get; init; }
    public required string Sql { get; init; }
    public StepStatus Status { get; set; } = StepStatus.Pending;
    public string? Message { get; set; }
}

public class SessionState
{
    public required string Name { get; init; }
    public int? BackendPid { get; set; }
    public TxState State { get; set; } = TxState.Idle;
    public string IsolationLevel { get; set; } = "read committed";
    public long? TxId { get; set; }
}

// Mirrors the interesting columns of pg_locks.
public record LockRow(int Pid, string LockType, string? Relation, string Mode, bool Granted);

// Mirrors the hidden system columns of a heap tuple.
public record RowVersion(string Ctid, long Xmin, long Xmax, string Data);
