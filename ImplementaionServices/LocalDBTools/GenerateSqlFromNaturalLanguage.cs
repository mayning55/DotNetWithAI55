using System;
using System.Text;
using Contracts.LocalDBInterfaces;
using Microsoft.Extensions.AI;
using Models.LocalDBModels;

namespace ImplementaionServices.LocalDBTools;

public class GenerateSqlFromNaturalLanguage : ISqlGeneratorService
{
    private readonly IChatClient chatClient;
    public GenerateSqlFromNaturalLanguage(IChatClient chatClient)
    {
        this.chatClient = chatClient;
    }
    async Task<string> ISqlGeneratorService.GenerateSqlFromNaturalLanguage(string userInput, DatabaseSchema dbschema)
    {
        var messags = BuildSystemPrompt(userInput, dbschema);
        try
        {
            var response = await chatClient.GetResponseAsync(messags);
            var sqlstring = response?.Messages?.LastOrDefault()?.Text ?? "";
            if (string.IsNullOrWhiteSpace(sqlstring))
            {
                return "";
            }
            var usage = response?.Usage;
            if (usage != null)
            {
                Console.WriteLine($"输入 Token: {usage.InputTokenCount}");
                Console.WriteLine($"输出 Token: {usage.OutputTokenCount}");
                Console.WriteLine($"总 Token: {usage.TotalTokenCount}");
            }
            return sqlstring;
        }
        catch (Exception)
        {
            throw new InvalidOperationException("AI 返回的内容为空，无法生成 SQL。");
        }
    }
    private List<ChatMessage> BuildSystemPrompt(string userInput, DatabaseSchema dbschema)
    {

        var sb = new StringBuilder();
        sb.AppendLine("你是一个SQL查询生成专家。请根据以下数据库结构，将用户的自然语言问题转换为准确、高效的MSSQL查询语句。");
        sb.AppendLine();
        sb.AppendLine("数据库结构如下：");
        sb.AppendLine();

        foreach (var table in dbschema.Tables)
        {
            sb.AppendLine($"表名: {table.Schema}.{table.Name}");
            sb.AppendLine("列:");
            foreach (var column in table.Columns)
            {
                sb.AppendLine($"    - `{column.Name}` ({column.DataType}){(column.IsNullable ? " NULL" : " NOT NULL")}");
            }
            if (table.ForeignKeys.Any())
            {
                sb.AppendLine("外键关系:");
                foreach (var fk in table.ForeignKeys)
                {
                    sb.AppendLine($"    - `{fk.ColumnName}` 引用 `{fk.ReferencedTable}`(`{fk.ReferencedColumn}`)");
                }
            }
            sb.AppendLine();
        }

        sb.AppendLine("重要要求：");
        sb.AppendLine("1.  只输出SQL查询语句，不能生成INSERT、UPDATE、DELETE等修改数据或删除数据的语句。");
        sb.AppendLine("2.  仅输出查询语句的字符串内容。不要包含任何解释、Markdown标记或其他文本");
        sb.AppendLine("3.  保证SQL语句符合MS SQL Server语法。");
        sb.AppendLine("4.  如果需要关联多个表，使用适当的JOIN语句。可根据数据库结构中的外键关系进行表关联。");
        sb.AppendLine("5.  如果用户的问题无法理解或无法转换为SQL，请输出一个简单的错误提示，例如：'ERROR: 无法理解您的需求。'");
        sb.AppendLine("示例：输入：销售总额是多少？ 输出：SELECT SUM(price * quantity) AS total_sales FROM dbo.sales;");
        sb.AppendLine();
        List<ChatMessage> messages = new List<ChatMessage>
        {
            new ChatMessage(ChatRole.System, sb.ToString()),
            new ChatMessage(ChatRole.User, userInput),
        };
        return messages;
    }
}
