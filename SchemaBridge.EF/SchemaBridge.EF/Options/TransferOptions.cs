namespace SchemaBridge.EF.Options;

/// <summary>
/// Defines runtime configuration options for the data transfer process.
/// </summary>
public class TransferOptions
{
    /// <summary>
    /// Specifies the maximum number of records to load from the source database
    /// in a single transfer batch.
    /// Smaller values reduce memory footprint; larger values increase throughput.
    /// </summary>
    public int Take { get; set; }
    
    /// <summary>
    /// Defines an optional delay applied after each batch has been processed.
    /// </summary>
    public TimeSpan Pause { get; set; } = TimeSpan.Zero;
}