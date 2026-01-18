using Microsoft.EntityFrameworkCore;
using SchemaBridge.EF.Tests.NewContext.Models;

namespace SchemaBridge.EF.Tests.NewContext;

public class NewDataContext(DbContextOptions options) : DbContext(options)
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