using System;

namespace Models.LocalDBModels;

public class DatabaseSchema
{
    public List<TableInfo> Tables { get; set; } = new List<TableInfo>();
}
