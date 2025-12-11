namespace SchemaBridge.EF.Helpers.Models;

/// <summary>
/// Represents a record that failed to transfer, including its identifier and error message.
/// </summary>
public class FailedItem<TId>
{
    /// <summary>
    /// ID
    /// </summary>
    public required TId Id { get; set; }
    
    /// <summary>
    /// Error message
    /// </summary>
    public string Error { get; set; } = string.Empty;
}