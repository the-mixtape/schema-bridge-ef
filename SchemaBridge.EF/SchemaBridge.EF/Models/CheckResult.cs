namespace SchemaBridge.EF.Models;

public class CheckResult
{
    public bool IsSuccess { get; set; }
    public long CountOldTableData { get; set; }
    public long CountNewTableData { get; set; }

    public override string ToString()
    {
        return
            $@"Check Result:
  Is Success:               {IsSuccess}
  Old Table Num of Rows:    {CountOldTableData}
  New Table Num of Rows:    {CountNewTableData}
";
    }
}