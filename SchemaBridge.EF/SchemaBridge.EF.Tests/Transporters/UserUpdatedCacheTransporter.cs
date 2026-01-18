using EFCore.BulkExtensions;
using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Interfaces;
using SchemaBridge.EF.Tests.Extensions;
using SchemaBridge.EF.Tests.NewContext;
using SchemaBridge.EF.Tests.OldCachedContext;
using NewModels = SchemaBridge.EF.Tests.NewContext.Models;
using OldModels = SchemaBridge.EF.Tests.OldContext.Models;
using CacheModels = SchemaBridge.EF.Tests.OldCachedContext.Cache;

namespace SchemaBridge.EF.Tests.Transporters;

public class UserUpdatedCacheTransporter : IUpdatedCacheTransporter<long, OldCachedDataContext, NewDataContext>
{
    private List<long>? _oldIdTransfered;
    private List<OldModels.User>? _oldData;
    private List<NewModels.User>? _newData;
    private List<CacheModels.UserUpdatedCache>? _oldDataCache;

    public static Task<long> GetExpectedTotalRows(OldCachedDataContext dbOld, CancellationToken cancellationToken)
    {
        return dbOld.UserUpdatedCache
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
        var query = dbOld.UserUpdatedCache.AsQueryable();
        if (skip is { Length: > 0 })
        {
            var skipSet = skip.ToHashSet();
            query = query.Where(x => !skipSet.Contains(x.Id));
        }

        _oldDataCache = await query
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Take(take)
            .ToListAsync(cancellationToken);
        _oldIdTransfered = _oldDataCache.Select(x => x.Id).ToList();
        _oldData = await dbOld.Users
            .AsNoTracking()
            .Where(x => _oldIdTransfered.Contains(x.Id))
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<long> SaveNewData(NewDataContext dbNew, CancellationToken cancellationToken)
    {
        if (_oldData == null || _oldIdTransfered == null || _oldIdTransfered.Count == 0 ||
            _oldData.Count == 0) return 0;
        _newData = await dbNew.Users
            .Where(x => _oldIdTransfered.Contains(x.Id))
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
        foreach (var item in _oldData)
        {
            var newItem = _newData.FirstOrDefault(x => x.Id == item.Id);
            newItem?.UpdateEntity(item);
        }

        dbNew.Users.UpdateRange(_newData);
        await dbNew.SaveChangesAsync(cancellationToken);
        return _newData.Count;
    }
}