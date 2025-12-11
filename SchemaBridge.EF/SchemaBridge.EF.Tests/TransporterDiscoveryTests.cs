using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Helpers;
using SchemaBridge.EF.Interfaces;

namespace SchemaBridge.EF.Tests;

public class TransporterDiscoveryTests
{
    private class OldContext(DbContextOptions<OldContext> options) : DbContext(options);

    private class NewContext(DbContextOptions<NewContext> options) : DbContext(options);

    private class TestTableTransporter : ITableTransporter<long, OldContext, NewContext>
    {
        public static Task<long> GetExpectedTotalRows(OldContext dbOld, NewContext dbNew,
            CancellationToken cancellationToken)
            => Task.FromResult(0L);

        public Task<long> GetLastId(NewContext dbNew, CancellationToken cancellationToken)
            => Task.FromResult(0L);

        public Task GetOldData(OldContext dbOld, long[] skip, int take, CancellationToken cancellationToken)
            => Task.CompletedTask;

        public Task<long> SaveNewData(NewContext dbNew, CancellationToken cancellationToken)
            => Task.FromResult(0L);

        public List<long>? GetFailedIds() => null;
    }

    [Fact]
    public void FindTableTransporters_ReturnsDescriptor_ForMatchingTransporter()
    {
        var descriptors = TransporterDiscovery.FindTableTransporters<OldContext, NewContext>();
        var descriptor = Assert.Single(descriptors);
        Assert.Equal(typeof(TestTableTransporter), descriptor.TransporterType);
        Assert.Equal(typeof(long), descriptor.IdType);
    }
}