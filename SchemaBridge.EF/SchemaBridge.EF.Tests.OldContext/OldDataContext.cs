using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Tests.OldContext.Models;

namespace SchemaBridge.EF.Tests.OldContext;

public class OldDataContext(DbContextOptions options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<User>(e =>
        {
            e.HasKey(x => x.Id);
        });
        
        base.OnModelCreating(mb);
    }
}