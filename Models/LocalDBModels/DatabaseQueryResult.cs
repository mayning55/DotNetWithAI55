using System;

namespace Models.LocalDBModels;

public class DatabaseQueryResult
{
    public DatabaseQueryResult()
    {
        ColumnNames = new List<string>();
        Rows = new List<List<string>>();
    }

    /// <summary>
    /// 查询返回的列名列表
    /// </summary>
    public List<string> ColumnNames { get; set; }

    /// <summary>
    /// 查询返回的数据行。
    /// </summary>
    public List<List<string>> Rows { get; set; }
    public bool IsSuccess { get; set; } = true;
    public string? ErrorMessage { get; set; }
}
