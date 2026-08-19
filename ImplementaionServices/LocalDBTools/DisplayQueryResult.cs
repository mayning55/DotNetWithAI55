using System;
using Models.LocalDBModels;

namespace ImplementaionServices.LocalDBTools;
/// <summary>
/// 数据库查询结果格式化输出。
/// </summary>
public class DisplayQueryResult
{
    public void DisplayResult(DatabaseQueryResult result)
    {
        {
            // 检查是否失败
            if (!result.IsSuccess)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"查询出错: {result.ErrorMessage}");
                Console.ResetColor();
                return;
            }

            if (result.ColumnNames.Count == 0)
            {
                Console.WriteLine("查询没有返回任何结果。");
                return;
            }

            // 计算每列的最大宽度
            var columnWidths = new List<int>();
            for (int i = 0; i < result.ColumnNames.Count; i++)
            {
                var maxWidth = result.ColumnNames[i].Length;

                foreach (var row in result.Rows)
                {
                    if (row[i].Length > maxWidth)
                    {
                        maxWidth = row[i].Length;
                    }
                }

                columnWidths.Add(maxWidth + 2); // 加上一些额外空间
            }

            // 打印表头
            Console.WriteLine();
            for (int i = 0; i < result.ColumnNames.Count; i++)
            {
                Console.Write(result.ColumnNames[i].PadRight(columnWidths[i]));
            }
            Console.WriteLine();

            // 打印分隔线
            for (int i = 0; i < result.ColumnNames.Count; i++)
            {
                Console.Write(new string('-', columnWidths[i]));
            }
            Console.WriteLine();

            // 打印数据行
            foreach (var row in result.Rows)
            {
                for (int i = 0; i < row.Count; i++)
                {
                    Console.Write(row[i].PadRight(columnWidths[i]));
                }
                Console.WriteLine();
            }

            Console.WriteLine($"\n共返回 {result.Rows.Count} 行记录。");
        }
    }
}
