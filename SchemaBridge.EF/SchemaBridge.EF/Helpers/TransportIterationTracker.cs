using System.Diagnostics;
using SchemaBridge.EF.Helpers.Models;

namespace SchemaBridge.EF.Helpers;

/// <summary>
/// Tracks timing and progress information for each transfer iteration,
/// producing aggregated statistics for logging and monitoring.
/// </summary>
public class TransportIterationTracker
{
    /// <summary>
    /// Number of completed iterations.
    /// </summary>
    public long Iterations { get; private set; }

    /// <summary>
    /// Expected total number of records to be transferred.
    /// </summary>
    public long ExpectedTotalRows { get; private set; }

    /// <summary>
    /// Total number of records transferred so far.
    /// </summary>
    public long TotalSaved { get; private set; }

    /// <summary>
    /// Duration of the GetLastId operation in the last iteration.
    /// </summary>
    public TimeSpan LastGetLastIdTime { get; private set; } = TimeSpan.Zero;

    /// <summary>
    /// Duration of the Get operation in the last iteration.
    /// </summary>
    public TimeSpan LastGetTime { get; private set; } = TimeSpan.Zero;

    /// <summary>
    /// Duration of the Save operation in the last iteration.
    /// </summary>
    public TimeSpan LastSaveTime { get; private set; } = TimeSpan.Zero;

    /// <summary>
    /// Total duration of the last iteration.
    /// </summary>
    public TimeSpan LastIterationTime { get; private set; } = TimeSpan.Zero;

    /// <summary>
    /// Cumulative duration of all iterations.
    /// </summary>
    public TimeSpan TotalIterationTime { get; private set; } = TimeSpan.Zero;

    /// <summary>
    /// Average duration of a single iteration.
    /// </summary>
    public TimeSpan AverageIterationTime =>
        Iterations > 0 ? TimeSpan.FromSeconds(TotalIterationTime.TotalSeconds / Iterations) : TimeSpan.Zero;

    /// <summary>
    /// Estimates the remaining time based on throughput of completed iterations.
    /// </summary>
    public TimeSpan EstimatedRemainingTime
    {
        get
        {
            if (TotalSaved == 0 || ExpectedTotalRows == 0) return TimeSpan.Zero;
            var avgPerRecord = TotalIterationTime.TotalSeconds / TotalSaved;
            var remaing = ExpectedTotalRows - TotalSaved;
            return TimeSpan.FromSeconds(avgPerRecord * remaing);
        }
    }

    /// <summary>
    /// Returns aggregated statistics for the current state of the tracker.
    /// </summary>
    public TransportTrackerStats Stats
    {
        get
        {
            return new TransportTrackerStats
            {
                IterationNumber = Iterations,
                GetLastIdDuration = LastGetLastIdTime,
                GetDuration = LastGetTime,
                SaveDuration = LastSaveTime,
                IterationDuration = LastIterationTime,
                AverageIterationMilliseconds = AverageIterationTime.TotalMilliseconds,
                EstimatedRemainingTime = EstimatedRemainingTime,
                TotalTransferredRows = TotalSaved,
                ExpectedTotalRows = ExpectedTotalRows
            };
        }
    }

    private readonly Stopwatch _stopwatch = new();

    /// <summary>
    /// Creates a new tracker for a given number of expected total records.
    /// </summary>
    public TransportIterationTracker(long expectedTotalRows)
    {
        ExpectedTotalRows = expectedTotalRows;
    }

    /// <summary>
    /// Starts timing of a new iteration.
    /// </summary>
    public void StartIteration()
    {
        _stopwatch.Restart();
    }

    /// <summary>
    /// Completes the current iteration and updates accumulated metrics.
    /// </summary>
    public void EndIteration()
    {
        _stopwatch.Stop();
        LastIterationTime = _stopwatch.Elapsed;
        Iterations++;
        TotalIterationTime += LastIterationTime;
    }

    /// <summary>
    /// Marks the completion of the GetLastId step.
    /// </summary>
    public void MarkGetLastId()
    {
        LastGetLastIdTime = _stopwatch.Elapsed;
    }

    /// <summary>
    /// Marks the completion of the Get step.
    /// </summary>
    public void MarkGet()
    {
        LastGetTime = _stopwatch.Elapsed - LastGetLastIdTime;
    }

    /// <summary>
    /// Marks the completion of the Save step and increments transferred record count.
    /// </summary>
    public void MarkSave(long savedCount)
    {
        LastSaveTime = _stopwatch.Elapsed - LastGetTime;
        TotalSaved += savedCount;
    }
}