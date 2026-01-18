using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Interfaces;

namespace SchemaBridge.EF.Tests.DiscoveryTests.Transporters;

internal class OtherOldContext(DbContextOptions<OtherOldContext> options) : DbContext(options);
internal class OtherNewContext(DbContextOptions<OtherNewContext> options) : DbContext(options);

// Should NOT be discovered because contexts are different
internal class OtherContextTransporter : ITableTransporter<long, OtherOldContext, OtherNewContext>
{
    public static Task<long> GetExpectedTotalRows(OtherOldContext dbOld, OtherNewContext dbNew, CancellationToken cancellationToken)
        => Task.FromResult(0L);

    public Task<long> GetLastId(OtherNewContext dbNew, CancellationToken cancellationToken)
        => Task.FromResult(0L);

    public Task GetOldData(OtherOldContext dbOld, long[] skip, int take, CancellationToken cancellationToken)
        => Task.CompletedTask;

    public Task<long> SaveNewData(OtherNewContext dbNew, CancellationToken cancellationToken)
        => Task.FromResult(0L);

    public List<long>? GetFailedIds() => null;
}