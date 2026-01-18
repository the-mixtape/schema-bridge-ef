using SchemaBridge.EF.Interfaces;
using SchemaBridge.EF.Tests.NewContext;
using SchemaBridge.EF.Tests.OldCachedContext;

namespace SchemaBridge.EF.Tests.DiscoveryTests.Transporters;

// Should NOT be discovered because it has open generic parameters
internal class GenericTransporter<T> : ITableTransporter<long, OldCachedDataContext, NewDataContext>
{
    public static Task<long> GetExpectedTotalRows(OldCachedDataContext dbOld, NewDataContext dbNew, CancellationToken cancellationToken)
        => Task.FromResult(0L);

    public Task<long> GetLastId(NewDataContext dbNew, CancellationToken cancellationToken)
        => Task.FromResult(0L);

    public Task GetOldData(OldCachedDataContext dbOld, long[] skip, int take, CancellationToken cancellationToken)
        => Task.CompletedTask;

    public Task<long> SaveNewData(NewDataContext dbNew, CancellationToken cancellationToken)
        => Task.FromResult(0L);

    public List<long>? GetFailedIds() => null;
}