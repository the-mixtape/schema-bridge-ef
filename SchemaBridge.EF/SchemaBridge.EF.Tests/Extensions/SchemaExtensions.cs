using NewModels = SchemaBridge.EF.Tests.NewContext.Models;
using OldModels = SchemaBridge.EF.Tests.OldContext.Models;

namespace SchemaBridge.EF.Tests.Extensions;

public static class SchemaExtensions
{
    public static NewModels.User ToNew(this OldModels.User entity)
        => new NewModels.User
        {
            Id = entity.Id,
            FirstName = entity.FirstName,
            LastName = entity.LastName,
        };
    
    public static void UpdateEntity(this NewModels.User entity, OldModels.User orig)
    {
        entity.FirstName = orig.FirstName;
        entity.LastName = orig.LastName;
    }
}