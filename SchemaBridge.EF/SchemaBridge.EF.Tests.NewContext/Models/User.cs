namespace SchemaBridge.EF.Tests.NewContext.Models;

public class User
{
    
    public long Id { get; set; }   
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}