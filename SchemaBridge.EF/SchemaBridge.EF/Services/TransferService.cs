using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SchemaBridge.EF.Helpers;
using SchemaBridge.EF.Interfaces;
using SchemaBridge.EF.Options;

namespace SchemaBridge.EF.Services;

/// <summary>
/// Executes table transfer operations for all discovered table transporters.
/// </summary>
public class TransferService<TOldContext, TNewContext>(
    IOptions<TransferOptions> options,
    DbContextOptions<TOldContext> dbOld,
    DbContextOptions<TNewContext> dbNew,
    ILogger logger)
    : ITransferService
    where TOldContext : DbContext
    where TNewContext : DbContext
{
    private readonly TransferOptions _options = options.Value;
    private ILogger Logger { get; } = logger;

    /// <summary>
    /// Executes the data transfer operation.
    /// </summary>
    public async Task Execute(CancellationToken cancellationToken)
    {
        await TransferTables(cancellationToken);
        await TransferUpdatedCache(cancellationToken);
        await TransferRemovedCache(cancellationToken);
        await CheckTables(cancellationToken);
    }

    protected async Task TransferTables(CancellationToken cancellationToken)
    {
        var descriptors = TransporterDiscovery.FindTableTransporters<TOldContext, TNewContext>();
        foreach (var descriptor in descriptors)
            await TransportTableDynamic(descriptor.TransporterType, descriptor.IdType, cancellationToken);
    }

    protected async Task TransferUpdatedCache(CancellationToken cancellationToken)
    {
        var descriptors = TransporterDiscovery.FindUpdatedCacheTransporters<TOldContext, TNewContext>();
        foreach (var descriptor in descriptors)
            await TransportUpdatedCacheDynamic(descriptor.TransporterType, descriptor.IdType, cancellationToken);
    }

    protected async Task TransferRemovedCache(CancellationToken cancellationToken)
    {
        var descriptors = TransporterDiscovery.FindRemovedCacheTransporters<TOldContext, TNewContext>();
        foreach (var descriptor in descriptors)
            await TransportRemovedCacheDynamic(descriptor.TransporterType, descriptor.IdType, cancellationToken);
    }

    protected async Task CheckTables(CancellationToken cancellationToken)
    {
        var descriptors = TransporterDiscovery.FindTableCheckers<TOldContext, TNewContext>();
        foreach (var descriptor in descriptors)
            await CheckTableDynamic(descriptor.CheckerType, cancellationToken);
    }

    protected TOldContext CreateOldContext()
        => (TOldContext)Activator.CreateInstance(typeof(TOldContext), dbOld)!;

    protected TNewContext CreateNewContext()
        => (TNewContext)Activator.CreateInstance(typeof(TNewContext), dbNew)!;

    /// <summary>
    /// Dynamic invocation of TransportTable&lt;TTransporter, TId&gt; using types from descriptor.
    /// </summary>
    private Task TransportTableDynamic(Type transporterType, Type idType, CancellationToken cancellationToken)
    {
        var method = typeof(TransferService<TOldContext, TNewContext>)
            .GetMethod(nameof(TransportTable), BindingFlags.Instance | BindingFlags.NonPublic)!;

        var generic = method.MakeGenericMethod(transporterType, idType);
        return (Task)generic.Invoke(this, [cancellationToken])!;
    }

    private Task TransportUpdatedCacheDynamic(Type transporterType, Type idType, CancellationToken cancellationToken)
    {
        var method = typeof(TransferService<TOldContext, TNewContext>)
            .GetMethod(nameof(TransportUpdatedCacheTable), BindingFlags.Instance | BindingFlags.NonPublic)!;

        var generic = method.MakeGenericMethod(transporterType, idType);
        return (Task)generic.Invoke(this, [cancellationToken])!;
    }

    private Task TransportRemovedCacheDynamic(Type transporterType, Type idType, CancellationToken cancellationToken)
    {
        var method = typeof(TransferService<TOldContext, TNewContext>)
            .GetMethod(nameof(TransportRemovedCacheTable), BindingFlags.Instance | BindingFlags.NonPublic)!;

        var generic = method.MakeGenericMethod(transporterType, idType);
        return (Task)generic.Invoke(this, [cancellationToken])!;
    }

    private Task CheckTableDynamic(Type checkerType, CancellationToken cancellationToken)
    {
        var method = typeof(TransferService<TOldContext, TNewContext>)
            .GetMethod(nameof(CheckTable), BindingFlags.Instance | BindingFlags.NonPublic)!;

        var generic = method.MakeGenericMethod(checkerType);
        return (Task)generic.Invoke(this, [cancellationToken])!;
    }

    /// <summary>
    /// Generic table transfer for a single transporter.
    /// </summary>
    protected async Task TransportTable<TTransporter, TId>(CancellationToken cancellationToken)
        where TTransporter : ITableTransporter<TId, TOldContext, TNewContext>, new()
    {
        var transportName = typeof(TTransporter).Name;
        Logger.LogInformation($"{transportName} started");

        var failedIdStore = new FailedIdStore<TId>($"{transportName}Fails.json");

        TransportIterationTracker? tracker;
        {
            await using var oldDb = CreateOldContext();
            await using var newDb = CreateNewContext();
            var expectedTotalRows = await TTransporter.GetExpectedTotalRows(oldDb, newDb, cancellationToken);
            tracker = new TransportIterationTracker(expectedTotalRows);
        }

        while (!cancellationToken.IsCancellationRequested)
        {
            await using var oldDb = CreateOldContext();
            await using var newDb = CreateNewContext();

            var transporter = new TTransporter();
            try
            {
                var failedIds = failedIdStore.GetIds();
                tracker.StartIteration();

                await transporter.GetLastId(newDb, cancellationToken);
                tracker.MarkGetLastId();

                await transporter.GetOldData(oldDb, failedIds, _options.Take, cancellationToken);
                tracker.MarkGet();

                var count = await transporter.SaveNewData(newDb, cancellationToken);
                if (count == 0) break;
                tracker.MarkSave(count);
                tracker.EndIteration();

                Logger.LogInformation($"\n{transportName}.{tracker.Stats}\n");
            }
            catch (Exception ex)
            {
                var failedIds = transporter.GetFailedIds();
                if (failedIds != null && failedIds.Any()) failedIdStore.AddRange(failedIds, ex.Message);
                Logger.LogError($"{transportName} has error: {ex.GetType()}.{ex.Message}");
            }

            await Task.Delay(_options.Pause, cancellationToken);
        }

        Logger.LogInformation($"{transportName} completed");
    }

    /// <summary>
    /// Transfers "updated cache" records using a cache transporter.
    /// This workflow loads cache entries from old DB, writes them to new DB, and then clears the cache in old DB.
    /// </summary>
    protected async Task TransportUpdatedCacheTable<T, TId>(CancellationToken token)
        where T : IUpdatedCacheTransporter<TId, TOldContext, TNewContext>, new()
    {
        var transportName = typeof(T).Name;
        Logger.LogInformation($"=== {transportName} started ===");

        var failedIdStore = new FailedIdStore<TId>($"{transportName}Fails.json");

        TransportIterationTracker? tracker = null;
        {
            await using var oldDb = CreateOldContext();
            var expectedTotalRows = await T.GetExpectedTotalRows(oldDb, token);
            tracker = new(expectedTotalRows);
        }

        while (!token.IsCancellationRequested)
        {
            await using var oldDb = CreateOldContext();
            await using var newDb = CreateNewContext();

            var transporter = new T();
            try
            {
                var failedIds = failedIdStore.GetIds();
                tracker.StartIteration();
                tracker.MarkGetLastId();

                await transporter.GetOldData(oldDb, failedIds, _options.Take, token);
                tracker.MarkGet();

                var count = await transporter.SaveNewData(newDb, token);
                if (count == 0) break;
                tracker.MarkSave(count);

                await transporter.DeleteCache(oldDb, token);
                tracker.EndIteration();

                Logger.LogInformation($"\n{transportName}.{tracker.Stats}\n");
            }
            catch (Exception ex)
            {
                var failedIds = transporter.GetFailedIds();
                if (failedIds != null && failedIds.Any()) failedIdStore.AddRange(failedIds, ex.Message);
                Logger.LogError($"{transportName} has error: {ex.GetType()}.{ex.Message}");
            }

            await Task.Delay(_options.Pause, token);
        }

        Logger.LogInformation($"=== {transportName} completed. ===\n");
    }

    /// <summary>
    /// Transfers "removed cache" records using a cache transporter.
    /// This workflow loads cache entries from old DB, removes matching data in new DB, and then clears the cache in old DB.
    /// </summary>
    protected async Task TransportRemovedCacheTable<T, TId>(CancellationToken token)
        where T : IRemovedCacheTransporter<TId, TOldContext, TNewContext>, new()
    {
        var transportName = typeof(T).Name;
        Logger.LogInformation($"=== {transportName} started ===");

        var failedIdStore = new FailedIdStore<TId>($"{transportName}Fails.json");

        TransportIterationTracker? tracker = null;
        {
            await using var oldDb = CreateOldContext();
            var expectedTotalRows = await T.GetExpectedTotalRows(oldDb, token);
            tracker = new(expectedTotalRows);
        }

        while (!token.IsCancellationRequested)
        {
            await using var oldDb = CreateOldContext();
            await using var newDb = CreateNewContext();

            var transporter = new T();
            try
            {
                var failedIds = failedIdStore.GetIds();
                tracker.StartIteration();
                tracker.MarkGetLastId();

                await transporter.GetOldData(oldDb, failedIds, _options.Take, token);
                tracker.MarkGet();

                var count = await transporter.RemoveNewData(newDb, token);
                if (count == 0) break;
                tracker.MarkSave(count);

                await transporter.DeleteCache(oldDb, token);
                tracker.EndIteration();

                Logger.LogInformation($"\n{transportName}.{tracker.Stats}\n");
            }
            catch (Exception ex)
            {
                var failedIds = transporter.GetFailedIds();
                if (failedIds != null && failedIds.Any()) failedIdStore.AddRange(failedIds, ex.Message);
                Logger.LogError($"{transportName} has error: {ex.GetType()}.{ex.Message}");
            }

            await Task.Delay(_options.Pause, token);
        }

        Logger.LogInformation($"=== {transportName} completed. ===\n");
    }

    /// <summary>
    /// Runs a post-transfer checker that compares data state between source and target databases.
    /// </summary>
    protected async Task CheckTable<T>(CancellationToken token)
        where T : ITableChecker<TOldContext, TNewContext>, new()
    {
        if (token.IsCancellationRequested) return;

        var transportName = typeof(T).Name;

        await using var oldDb = CreateOldContext();
        await using var newDb = CreateNewContext();

        var checker = new T();
        var result = await checker.CheckTables(oldDb, newDb, token);

        Logger.LogInformation($"\n{transportName}.{result}\n");
    }
}