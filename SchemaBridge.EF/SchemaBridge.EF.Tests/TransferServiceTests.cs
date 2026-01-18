using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SchemaBridge.EF.Options;
using SchemaBridge.EF.Services;
using SchemaBridge.EF.Tests.Checkers;
using SchemaBridge.EF.Tests.Helpers;
using SchemaBridge.EF.Tests.NewContext;
using SchemaBridge.EF.Tests.OldCachedContext;
using Xunit.Abstractions;
using OldModels = SchemaBridge.EF.Tests.OldContext.Models;
using CacheModels = SchemaBridge.EF.Tests.OldCachedContext.Cache;

namespace SchemaBridge.EF.Tests;

public class TransferServiceTests(ITestOutputHelper output)
{
    [Fact]
    public async Task Execute_TransfersData_FromOldToNew_AndRunsCheckers()
    {
        // Arrange: unique in-memory DB names per test
        var oldDbName = $"old-{Guid.NewGuid()}";
        var newDbName = $"new-{Guid.NewGuid()}";

        var oldOptions = new DbContextOptionsBuilder<OldCachedDataContext>()
            .UseInMemoryDatabase(oldDbName)
            .Options;

        var newOptions = new DbContextOptionsBuilder<NewDataContext>()
            .UseInMemoryDatabase(newDbName)
            .Options;

        await using var dbNew = new NewDataContext(newOptions);
        await using var dbOld = new OldCachedDataContext(oldOptions);

        // seed old DB
        {
            await dbOld.Users.AddRangeAsync(
                new OldModels.User { Id = 1, FirstName = "Ivan", LastName = "Ivanov" },
                new OldModels.User { Id = 2, FirstName = "Petr", LastName = "Ivanov" },
                new OldModels.User { Id = 3, FirstName = "Mishail", LastName = "Ivanov" }
            );

            await dbOld.UserUpdatedCache.AddRangeAsync(
                new CacheModels.UserUpdatedCache { Id = 1 }
            );

            await dbOld.UserRemovedCache.AddRangeAsync(
                new CacheModels.UserRemovedCache() { Id = 5 }
            );

            await dbOld.SaveChangesAsync();
        }

        var options = Microsoft.Extensions.Options.Options.Create(new TransferOptions
        {
            Take = 2,
            Pause = TimeSpan.FromMilliseconds(100)
        });

        var logger = GetLogger();
        var service =
            new TransferService<OldCachedDataContext, NewDataContext>(options, oldOptions, newOptions, logger);
        await service.Execute(CancellationToken.None);

        // Assert
        {
            var users = await dbNew.Users.OrderBy(x => x.Id).ToListAsync();
            Assert.Equal(3, users.Count);
            Assert.Equal([1L, 2L, 3L], users.Select(x => x.Id).ToArray());
        }

        // Additional assert: checker would consider it successful
        {
            var checker = new UsersChecker();
            var result = await checker.CheckTables(dbOld, dbNew, CancellationToken.None);
            Assert.True(result.IsSuccess);
            Assert.Equal(result.CountOldTableData, result.CountNewTableData);
        }
    }

    private ILogger GetLogger()
    {
        return new TestOutputLogger<TransferService<OldCachedDataContext, NewDataContext>>(output);
    }
}