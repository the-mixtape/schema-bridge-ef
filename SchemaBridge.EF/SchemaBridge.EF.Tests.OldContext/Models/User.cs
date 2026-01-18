namespace SchemaBridge.EF.Tests.OldContext.Models;

public class User
{
    public long Id { get; set; }   
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}