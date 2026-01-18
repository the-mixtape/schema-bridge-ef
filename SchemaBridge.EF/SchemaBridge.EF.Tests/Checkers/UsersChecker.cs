using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Interfaces;
using SchemaBridge.EF.Models;
using SchemaBridge.EF.Tests.NewContext;
using SchemaBridge.EF.Tests.OldCachedContext;

namespace SchemaBridge.EF.Tests.Checkers;

public class UsersChecker : ITableChecker<OldCachedDataContext, NewDataContext>
{
    public async Task<CheckResult> CheckTables(OldCachedDataContext dbOld, NewDataContext dbNew, CancellationToken cancellationToken)
    {
        var oldCount = await dbOld.Users.AsNoTracking().CountAsync(cancellationToken);
        var newCount = await dbNew.Users.AsNoTracking().CountAsync(cancellationToken);
        return new CheckResult
        {
            IsSuccess = oldCount == newCount,
            CountOldTableData = oldCount,
            CountNewTableData = newCount,
        };
    }
}