using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Interfaces;
using SchemaBridge.EF.Tests.NewContext;
using SchemaBridge.EF.Tests.OldCachedContext;
using NewModels = SchemaBridge.EF.Tests.NewContext.Models;
using CacheModels = SchemaBridge.EF.Tests.OldCachedContext.Cache;

namespace SchemaBridge.EF.Tests.Transporters;

public class UserRemovedCacheTransporter : IRemovedCacheTransporter<long, OldCachedDataContext, NewDataContext>
{
    private List<long>? _oldIdTransfered;
    private List<NewModels.User>? _newData;
    private List<CacheModels.UserRemovedCache>? _oldDataCache;

    public static Task<long> GetExpectedTotalRows(OldCachedDataContext dbOld, CancellationToken cancellationToken)
    {
        return dbOld.UserRemovedCache
            .AsNoTracking()
            .LongCountAsync(cancellationToken);
    }

    public Task DeleteCache(OldCachedDataContext dbOld, CancellationToken cancellationToken)
    {
        return _oldDataCache != null
            ? dbOld.BulkDeleteAsync(_oldDataCache, cancellationToken: cancellationToken)
            : Task.CompletedTask;
    }

    public List<long>? GetFailedIds()
    {
        if (_newData == null || !_newData.Any()) return null;
        return _newData.Select(x => x.Id).ToList();
    }

    public async Task GetOldData(OldCachedDataContext dbOld, long[]? skip, int take,
        CancellationToken cancellationToken)
    {
        var query = dbOld.UserRemovedCache.AsQueryable();
        if (skip is { Length: > 0 })
        {
            var skipSet = skip.ToHashSet();
            query = query.Where(x => !skipSet.Contains(x.Id));
        }

        _oldDataCache = await query.AsNoTracking().OrderBy(x => x.Id).Take(take).ToListAsync(cancellationToken);
        _oldIdTransfered = _oldDataCache.Select(x => x.Id).ToList();
    }

    public async Task<long> RemoveNewData(NewDataContext dbNew, CancellationToken cancellationToken)
    {
        if (_oldIdTransfered == null || _oldIdTransfered.Count == 0) return 0;
        _newData = await dbNew.Users
            .AsNoTracking()
            .Where(x => _oldIdTransfered.Contains(x.Id))
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);

        if (_newData.Count != 0)
        {
            dbNew.Users.RemoveRange(_newData);
            await dbNew.SaveChangesAsync(cancellationToken);
        }

        return _newData.Count;
    }
}