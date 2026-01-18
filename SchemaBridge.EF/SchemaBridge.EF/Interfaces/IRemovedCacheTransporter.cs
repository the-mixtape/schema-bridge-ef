namespace SchemaBridge.EF.Interfaces;

public interface IRemovedCacheTransporter<TId, TOldContext, TNewContext>
{
    public static abstract Task<long> GetExpectedTotalRows(TOldContext dbOld, CancellationToken cancellationToken);
    public Task GetOldData(TOldContext dbOld, TId[] skip, int take, CancellationToken cancellationToken);
    public Task<long> RemoveNewData(TNewContext dbNew, CancellationToken cancellationToken);
    public Task DeleteCache(TOldContext dbOld, CancellationToken cancellationToken);
    public List<TId>? GetFailedIds();
}