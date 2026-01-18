using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Tests.OldCachedContext.Cache;
using SchemaBridge.EF.Tests.OldContext;
using SchemaBridge.EF.Tests.OldContext.Models;

namespace SchemaBridge.EF.Tests.OldCachedContext;

public class OldCachedDataContext(DbContextOptions options) : OldDataContext(options)
{
    /// <summary>
    /// 
    /// </summary>
    public DbSet<UserRemovedCache> UserRemovedCache { get; set; }

    /// <summary>
    /// 
    /// </summary>
    public DbSet<UserUpdatedCache> UserUpdatedCache { get; set; }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<UserUpdatedCache>().HasKey(x => new { x.Id });
        mb.Entity<UserRemovedCache>().HasKey(x => new { x.Id });
        mb.Entity<User>().ToTable(tb =>
        {
            tb.HasTrigger("UserUpdate");
            tb.HasTrigger("UserRemove");
        });
        
        base.OnModelCreating(mb);
    }
}