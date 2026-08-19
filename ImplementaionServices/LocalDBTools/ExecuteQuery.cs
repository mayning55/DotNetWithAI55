using System.Data;
using Microsoft.EntityFrameworkCore;
using Models.LocalDBModels;

namespace ImplementaionServices.LocalDBTools;

public class ExecuteQuery
{
    private readonly LcContext dbContext;
    public ExecuteQuery(LcContext dbContext)
    {
        this.dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext)); ;
    }
    /// <summary>
    /// 只给数据库查询的权限，或者对SQL语句作安全检查。
    /// </summary>
    /// <param name="sql"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public async Task<DatabaseQueryResult> ExecuteQueryAsync(string sql)
    {
        var result = new DatabaseQueryResult();

        var connection = dbContext.Database.GetDbConnection();

        var wasOpen = connection.State == ConnectionState.Open;
        if (!wasOpen) await connection.OpenAsync();

        try
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = sql;
                using (var reader = await command.ExecuteReaderAsync())
                {
                    // 获取列名
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        result.ColumnNames.Add(reader.GetName(i));
                    }

                    // 获取数据
                    while (await reader.ReadAsync())
                    {
                        var row = new List<string>();
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            var value = reader.IsDBNull(i) ? "NULL" : reader[i].ToString();
                            row.Add(value);
                        }
                        result.Rows.Add(row);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            result.IsSuccess = false;
            result.ErrorMessage = ex.Message;
        }
        finally
        {
            if (!wasOpen) await connection.CloseAsync();
        }

        return result;

    }
}
