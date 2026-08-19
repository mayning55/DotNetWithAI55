using Contracts.LocalDBInterfaces;
using ImplementaionServices;
using ImplementaionServices.ToolsCallingService;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;


namespace ToolsCallingDemo;

class Program
{
    static async Task Main(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();

        var services = new ServiceCollection();
        var serviceProvider = DemoConfigureServices.AIConfigureServices(services, configuration);
        var funClient = serviceProvider.GetRequiredService<IChatClient>();
        var sqlGeneratorService = serviceProvider.GetRequiredService<ISqlGeneratorService>();
        var orderService = serviceProvider.GetRequiredService<OrderDbService>();


        #region 本地函数
        // 添加本地函数
        var orderInit = new OrderInitService(orderService);
        ChatOptions chatOptions = new ChatOptions()
        {
            Tools =
            [
                AIFunctionFactory.Create(new GetWeatherAsync().GetWeather),
                AIFunctionFactory.Create(new ConvertCurrency().GetConvertCurrency),
                AIFunctionFactory.Create(orderInit.CreateCustInitAsync),
                AIFunctionFactory.Create(orderInit.CreateProductInitAsync),
                AIFunctionFactory.Create(orderInit.CreateOrderInitAsync),
            ]
        };
        #endregion
        #region 链式调用
        /// 简单的链式调用，模拟生成单据
        /// 客户，物品，数量
        /// 客户名称：未检测到先生成客户，
        /// 物品名称：未检测到先生成物品，
        /// 数量：物品的数量
        List<ChatMessage> conversation = new List<ChatMessage>()
                {
                    new ChatMessage(ChatRole.System,"你是一个非常优秀的人工智能助手，可以调用一些本地函数进行加强处理。")
                };
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("输入文本: ");
            Console.ResetColor();
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input) || input.Trim().ToLower() == "quit")
            {
                break;
            }
            conversation.Add(new ChatMessage(ChatRole.User, input));
            Console.ForegroundColor = ConsoleColor.Cyan;

            bool requireUserInput = false;
            string responseText = "";

            // 检查参数
            do
            {
                requireUserInput = false;

                var response = await funClient.GetResponseAsync(conversation, chatOptions);
                var latestMessage = response.Messages.LastOrDefault();
                foreach (var msg in response.Messages)
                {
                    conversation.Add(msg);
                }

                // 检查AI是否想要调用函数 (FunctionCallContent)
                var functionCalls = latestMessage.Contents.OfType<FunctionCallContent>().ToList();

                if (functionCalls.Any())
                {
                    foreach (var call in functionCalls)
                    {
                        // 获取函数信息和检查参数
                        var funcInfo = chatOptions.Tools.FirstOrDefault(t => t.Name == call.Name);
                        bool missingParams = false;
                        string missingParamName = "";
                        foreach (var arg in call.Arguments)
                        {
                            if (arg.Value == null || (arg.Value is string s && string.IsNullOrWhiteSpace(s)))
                            {
                                missingParams = true;
                                missingParamName = arg.Key;
                                break;
                            }
                        }
                        //如果缺少参数，提示录入。
                        if (missingParams)
                        {
                            Console.WriteLine($"\n(系统：函数 [{call.Name}] 缺少参数 [{missingParamName}])");
                            Console.ForegroundColor = ConsoleColor.Yellow;
                            Console.Write($"补充参数 {missingParamName}: ");
                            Console.ResetColor();

                            var userInput = Console.ReadLine();
                            conversation.Add(new ChatMessage(ChatRole.User, userInput));

                            // 带着新参数重新处理（仅测试，未做参数的准确性判断！！！！！）
                            requireUserInput = true;
                        }
                    }
                    if (requireUserInput) continue;
                }

                var textContent = latestMessage.Contents.OfType<TextContent>().FirstOrDefault();
                responseText = textContent?.Text ?? latestMessage.ToString();

                if (!string.IsNullOrWhiteSpace(responseText))
                {
                    Console.WriteLine(responseText);
                }

            }
            while (requireUserInput);
        }
    }
        #endregion
    #region 网络API调用
    //// 网络API调用

    // List<ChatMessage> conversationWeather = new List<ChatMessage>
    //                             {
    //                                 // 关键：系统提示词
    //                                 new ChatMessage(ChatRole.System,"你是一个非常优秀的人工智能助手，可以调用一些本地函数进行加强处理。"),
    //                                 new ChatMessage(ChatRole.User, "后天要去桂林市，要带伞吗？"),//后天要经广州市转车去桂林市，要带伞吗？
    //                             };
    // ChatResponse response = new ChatResponse();
    // try
    // {
    //     response = await funClient.GetResponseAsync(conversationWeather, chatOptions);
    //     var responseMessage = response.Messages?.LastOrDefault();
    //     if (responseMessage != null && !string.IsNullOrEmpty(responseMessage.Text))
    //     {
    //         conversationWeather.Add(new ChatMessage(ChatRole.Assistant, responseMessage.Text));//记录
    //     }
    // }
    // catch (Exception ex)
    // {
    //     System.Console.WriteLine($"Error:{ex.Message}");
    // }
    // System.Console.WriteLine(response);


    #endregion
    #region 本地数据库调用
    //// 调用本地数据库的示例，
    /// 将数据库结构给大模型进行判断，返回SQL查询语句。执行查询得出结果
    /// 测试数据是Leetcode3564. 季节性销售分析
    /*
    while (true)
    {
        Console.WriteLine("\n输入查询:");
        var inputText = Console.ReadLine();

        if (inputText?.Trim().ToLower() == "quit") break;
        if (string.IsNullOrWhiteSpace(inputText))
        {
            Console.WriteLine("不能为空。");
            continue;
        }


        DatabaseSchema dbSchemasInfo;
        string generatedSql = null;
        using (var scope = serviceProvider.CreateScope())
        {
            var extractor = scope.ServiceProvider.GetRequiredService<DBSchemaExtractor>();
            dbSchemasInfo = extractor.GetDatabaseSchema();
        }
        try
        {
            generatedSql = await sqlGeneratorService.GenerateSqlFromNaturalLanguage(inputText, dbSchemasInfo);
            Console.WriteLine($"生成的 SQL: {generatedSql}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"发生错误: {ex.Message}");
        }
        DatabaseQueryResult dqr;
        if (generatedSql.IsNullOrEmpty())
        {
            using (var sp = serviceProvider.CreateScope())
            {
                var executeQuery = sp.ServiceProvider.GetRequiredService<ExecuteQuery>();
                dqr = await executeQuery.ExecuteQueryAsync(generatedSql);
            }
            DisplayQueryResult dpqr = new DisplayQueryResult();
            dpqr.DisplayResult(dqr);
        }

    }
    */
    #endregion
    // 流式输出 IAsyncEnumerable<ChatResponseUpdate> 
    // await foreach (var update in funClient.GetStreamingResponseAsync(conversation,chatOptions))
    // {
    //     Console.Write(update);
    // }
    // var usage = response.Usage;
    // if (usage != null)
    // {
    //     Console.WriteLine($"输入 Token: {usage.InputTokenCount}");
    //     Console.WriteLine($"输出 Token: {usage.OutputTokenCount}");
    //     Console.WriteLine($"总 Token: {usage.TotalTokenCount}");
    // }
}

