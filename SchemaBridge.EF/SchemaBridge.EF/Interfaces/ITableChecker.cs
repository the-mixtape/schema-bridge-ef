using SchemaBridge.EF.Models;

namespace SchemaBridge.EF.Interfaces;

public interface ITableChecker<TOldContext, TNewContext>
{
    public Task<CheckResult> CheckTables(TOldContext dbOld, TNewContext dbNew, CancellationToken cancellationToken);
}