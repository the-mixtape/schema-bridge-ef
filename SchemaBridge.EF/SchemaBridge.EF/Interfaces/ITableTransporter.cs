using Microsoft.EntityFrameworkCore;

namespace SchemaBridge.EF.Interfaces;

/// <summary>
/// Defines a transport unit responsible for migrating a single logical table (entity set)
/// from an old database context to a new one. 
///
/// Implementations encapsulate all table-specific logic required to:
/// 1. Estimate the total amount of records to transfer.
/// 2. Load data batches from the source database.
/// 3. Persist transformed or mapped data into the target database.
/// 4. Track identifiers of records that failed to migrate.
///
/// This interface is the core building block of SchemaBridge.EF. 
/// Each entity/table that must be transferred should have its own transporter.
/// </summary>
/// <typeparam name="TId">
/// Primary identifier type used to track record order and resume operations (e.g., long, Guid).
/// </typeparam>
/// <typeparam name="TOldContext">
/// Source EF Core DbContext type representing the legacy or monolithic database.
/// </typeparam>
/// <typeparam name="TNewContext">
/// Destination EF Core DbContext type representing the new or migrated database.
/// </typeparam>
public interface ITableTransporter<TId, TOldContext, TNewContext>
    where TOldContext : DbContext
    where TNewContext : DbContext
{
    /// <summary>
    /// Calculates the total number of source records expected to be migrated.
    /// </summary>
    /// <param name="dbOld">The source database context.</param>
    /// <param name="dbNew">The target database context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// Total number of rows that should be transferred.
    /// </returns>
    public static abstract Task<long> GetExpectedTotalRows(TOldContext dbOld, TNewContext dbNew,
        CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves the last successfully transferred record identifier from the target database.
    /// </summary>
    /// <param name="dbNew">The target database context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The last transferred record ID, or a default value indicating that no records were migrated yet.
    /// </returns>
    public Task<TId> GetLastId(TNewContext dbNew, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a batch of source records that must be transferred.
    /// </summary>
    /// <param name="dbOld">The source database context.</param>
    /// <param name="skip">Array of record IDs that must be excluded from the batch (e.g., previously failed items).</param>
    /// <param name="take">Maximum number of records to load.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    public Task GetOldData(TOldContext dbOld, TId[] skip, int take, CancellationToken cancellationToken);

    /// <summary>
    /// Persists the previously loaded batch into the target database.
    /// </summary>
    /// <param name="dbNew">The target database context.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns></returns>
    public Task<long> SaveNewData(TNewContext dbNew, CancellationToken cancellationToken);

    /// <summary>
    /// Returns the list of record identifiers that failed to migrate during previous operations.
    /// </summary>
    /// <returns>
    /// A list of failed record IDs, or null if no failures occurred.
    /// </returns>
    public List<TId>? GetFailedIds();
}