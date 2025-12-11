namespace SchemaBridge.EF.Helpers.Models;

/// <summary>
/// Represents per-iteration performance statistics for a table transfer operation.
/// Used for logging and progress reporting.
/// </summary>
public class TransportTrackerStats
{
    /// <summary>
    /// Sequential number of the current iteration.
    /// </summary>
    public long IterationNumber { get; set; }

    /// <summary>
    /// Duration of the GetLastId step.
    /// </summary>
    public TimeSpan GetLastIdDuration { get; set; }

    /// <summary>
    /// Duration of the Get step (loading source records).
    /// </summary>
    public TimeSpan GetDuration { get; set; }

    /// <summary>
    /// Duration of the Save step (writing records to the target database).
    /// </summary>
    public TimeSpan SaveDuration { get; set; }

    /// <summary>
    /// Total duration of the current iteration.
    /// </summary>
    public TimeSpan IterationDuration { get; set; }

    /// <summary>
    /// Average duration of an iteration (in milliseconds).
    /// </summary>
    public double AverageIterationMilliseconds { get; set; }

    /// <summary>
    /// Estimated remaining time based on progress and average throughput.
    /// </summary>
    public TimeSpan EstimatedRemainingTime { get; set; }

    /// <summary>
    /// Total number of rows successfully transferred.
    /// </summary>
    public long TotalTransferredRows { get; set; }

    /// <summary>
    /// Expected total number of rows to be transferred.
    /// </summary>
    public long ExpectedTotalRows { get; set; }

    public override string ToString()
    {
        return
            $@"Iteration #{IterationNumber}:
  Time spent on Get LastId:  {GetLastIdDuration.TotalMilliseconds:F0} ms
  Time spent on Get:         {GetDuration.TotalMilliseconds:F0} ms
  Time spent on Save:        {SaveDuration.TotalMilliseconds:F0} ms
  Total iteration time:      {IterationDuration.TotalMilliseconds:F0} ms
  Average iteration time:    {AverageIterationMilliseconds:F0} ms
  Estimated time remaining:  {EstimatedRemainingTime:mm\:ss}
  Total rows transferred:    {TotalTransferredRows}/{ExpectedTotalRows}";
    }
}