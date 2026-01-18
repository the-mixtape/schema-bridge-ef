using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Interfaces;
using SchemaBridge.EF.Tests.Extensions;
using SchemaBridge.EF.Tests.NewContext;
using SchemaBridge.EF.Tests.OldCachedContext;
using NewModels = SchemaBridge.EF.Tests.NewContext.Models;
using OldModels = SchemaBridge.EF.Tests.OldContext.Models;

namespace SchemaBridge.EF.Tests.Transporters;

public class UserTableTransporter : ITableTransporter<long, OldCachedDataContext, NewDataContext>
{
    private long? _newLastId;
    private List<OldModels.User>? _oldData;
    private List<NewModels.User>? _newData;

    public static async Task<long> GetExpectedTotalRows(OldCachedDataContext dbOld, NewDataContext dbNew,
        CancellationToken cancellationToken)
    {
        var newLastId = await dbNew.Users
            .AsNoTracking()
            .Select(x => (long?)x.Id)
            .MaxAsync(cancellationToken);
        if (newLastId == null)
            return await dbOld.Users.AsNoTracking().LongCountAsync(cancellationToken);
        return await dbOld.Users.AsNoTracking().LongCountAsync(x => x.Id > newLastId, cancellationToken);
    }

    public List<long>? GetFailedIds()
    {
        if (_newData == null || !_newData.Any()) return null;
        return _newData.Select(x => x.Id).ToList();
    }

    public async Task<long> GetLastId(NewDataContext dbNew, CancellationToken cancellationToken)
    {
        _newLastId = await dbNew.Users
            .AsNoTracking()
            .Select(e => (long?)e.Id)
            .MaxAsync(cancellationToken);
        return _newLastId ?? 0;
    }

    public async Task GetOldData(OldCachedDataContext dbOld, long[]? skip, int take,
        CancellationToken cancellationToken)
    {
        var query = dbOld.Users.AsQueryable();
        if (_newLastId != null) query = query.Where(x => x.Id > _newLastId);
        if (skip is { Length: > 0 })
        {
            var skipSet = skip.ToHashSet();
            query = query.Where(x => !skipSet.Contains(x.Id));
        }

        _oldData = await query
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<long> SaveNewData(NewDataContext dbNew, CancellationToken cancellationToken)
    {
        if (_oldData == null || _oldData.Count == 0) return 0;
        _newData = _oldData.Select(x => x.ToNew()).ToList();
        if (_newData == null || _newData.Count == 0) return 0;
        await dbNew.Users.AddRangeAsync(_newData, cancellationToken);
        await dbNew.SaveChangesAsync(cancellationToken);
        return _newData.LongCount();
    }
}