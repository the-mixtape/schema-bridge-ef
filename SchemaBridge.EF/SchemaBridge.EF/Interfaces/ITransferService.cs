namespace SchemaBridge.EF.Interfaces;

/// <summary>
/// Represents a service that performs a complete data transfer process
/// using the configured table transporters and options.
/// </summary>
public interface ITransferService
{
    /// <summary>
    /// Executes the data transfer operation.
    /// </summary>
    Task Execute(CancellationToken cancellationToken);
}