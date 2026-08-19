using System.ClientModel;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OpenTelemetry.Trace;

namespace ChatAIDemo;
/// <summary>
/// .NET AI https://learn.microsoft.com/zh-cn/dotnet/ai/
/// SDK https://www.nuget.org/packages/Microsoft.Extensions.AI.OpenAI/#readme-body-tab
/// 智谱 https://docs.bigmodel.cn/cn/guide/develop/openai/introduction
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        // AI配置，读取UserSecrets中保存的API key
        var config = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
        var APIKey = config["AIKey"] ?? throw new Exception("APIKey获取异常！");
        var url = "https://open.bigmodel.cn/api/paas/v4";
        var model = "glm-5.2";

        //Chat
        IChatClient client = new OpenAI.Chat.ChatClient(model, new ApiKeyCredential(APIKey),
                    new OpenAI.OpenAIClientOptions() { Endpoint = new Uri(url) }).AsIChatClient();

        //配置OpenTelemetry输出
        var sourceName = Guid.NewGuid().ToString();
        var tracerProvider = OpenTelemetry.Sdk.CreateTracerProviderBuilder()
            .AddSource(sourceName)
            .AddConsoleExporter()
            .Build();
        // 缓存
        IDistributedCache cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        /// <summary>
        /// 在选项里添加本地函数。
        /// </summary>
        ChatOptions chatOptions = new()
        {
            //Tools = [AIFunctionFactory.Create(new GetWeathers().GetWeather)]
        };

        IChatClient funClient = new ChatClientBuilder(client)
                .UseFunctionInvocation() // 调用本地函数
                .UseDistributedCache(cache) //缓存
                                            //.UseOpenTelemetry(sourceName: "telemetryDemo", configure: c => c.EnableSensitiveData = true) // 监控明细（敏感）
                .Build();

        //对话历史
        List<ChatMessage> conversation = new List<ChatMessage>
                                    {
                                        // 关键：系统提示词
                                        new ChatMessage(ChatRole.System,"你是一个优秀的厨师。你会回答各种食物的煮法。优先考虑健康，其次是难易程度。最后，提供类似煮法的食物建议。"),
                                        new ChatMessage(ChatRole.User, "土豆"),
                                    };
        ChatResponse response = new ChatResponse();
        try
        {
            response = await funClient.GetResponseAsync(conversation, chatOptions);
            var responseMessage = response.Messages?.LastOrDefault();
            if (responseMessage != null && !string.IsNullOrEmpty(responseMessage.Text))
            {
                conversation.Add(new ChatMessage(ChatRole.Assistant, responseMessage.Text));//记录
            }
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"Error:{ex.Message}");
        }
        System.Console.WriteLine(response);


        // 流式输出 IAsyncEnumerable<ChatResponseUpdate> 
        // await foreach (var update in funClient.GetStreamingResponseAsync(conversation,chatOptions))
        // {
        //     Console.Write(update);
        // }
        var usage = response.Usage;
        if (usage != null)
        {
            Console.WriteLine($"输入 Token: {usage.InputTokenCount}");
            Console.WriteLine($"输出 Token: {usage.OutputTokenCount}");
            Console.WriteLine($"总 Token: {usage.TotalTokenCount}");
        }
    }
}
