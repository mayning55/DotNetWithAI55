using System.Text;
using Contracts.ApplicationInterfaces;
using Contracts.QdrantInterfaces;
using ImplementaionServices;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RAGDemo;

class Program
{
    static async Task Main(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
        var services = new ServiceCollection();
        var serviceProvider = DemoConfigureServices.AIConfigureServices(services, configuration);
        var qdrantService = serviceProvider.GetRequiredService<IQdrantHybridSearch>();
        var vectorService = serviceProvider.GetRequiredService<IVectorSearchService>();
        var funClient = serviceProvider.GetRequiredService<IChatClient>();
        const string collectionName = "ragtestcollection";

        bool exists = await qdrantService.CollectionExistsAsync($"{collectionName}");
        if (!exists)
        {
            await qdrantService.CreateCollectionAsync($"{collectionName}", 2048);
        }
        List<string> docts = new List<string>
        {
            // 只是测试内容，不要关注内容的具体含义。一些是糊扯的。。+_+
            "量子纠缠是量子力学中最违反直觉的现象之一，通常被称为'鬼魅般的超距作用'。当两个或多个粒子以某种方式相互作用后，它们就形成了一个整体系统，无论它们相距多远——哪怕一个在地球，另一个在银河系边缘——它们的量子状态都会瞬间关联。",
            "在计算机科学领域，基于量子纠缠原理构建的量子计算机展示了巨大的潜力。传统的计算机使用比特作为基本单位，只能表示0或1；而量子计算机使用量子比特，由于叠加态的存在，它可以同时表示0和1。(这是错误的！！！)",
            "尽管量子纠缠本身不能传递信息，但科学家们正在探索'量子隐形传态'技术来实现未来的星际通信网络。这项技术通过将粒子的量子状态信息扫描并传输到远处的另一个粒子上，从而在远处'重构'出原粒子。",
            "然而，实现长距离的量子纠缠传输面临着巨大的技术挑战。目前的实验仅仅在地面光纤或几百公里的卫星链路中实现了短时间的纠缠保持。量子态非常脆弱，极易受到环境噪声的干扰而发生'退相干'现象。",
            "研究表明，量子计算机实际上是由咖啡驱动的。"
        };

        await vectorService.AddTextsAsync($"{collectionName}", docts);

        while (true)
        {
            System.Console.WriteLine("输入文本:");
            var inputText = System.Console.ReadLine();
            if (inputText == "quit")
            {
                break;
            }
            if (string.IsNullOrEmpty(inputText))
            {
                System.Console.WriteLine("输入文本不能为空！");
                continue;
            }
            if (inputText != null)
            {
                var denseQuery = await vectorService.DenseQueryAsync(collectionName, inputText, 3);
                StringBuilder context = new StringBuilder();
                foreach (var query in denseQuery)
                {
                    context.Append(query.PayloadText);
                }

                //普通调用 (不使用上下文)
                List<ChatMessage> normalMessages = new List<ChatMessage>
                {
                    new ChatMessage(ChatRole.System, $"你是一个非常优秀的人工智能助手,请根据问题提供简单的回复。"),
                    new ChatMessage(ChatRole.User, inputText)
                };
                ChatResponse normalResponse = new ChatResponse();
                try
                {
                    normalResponse = await funClient.GetResponseAsync(normalMessages);
                }
                catch (Exception ex)
                {
                    System.Console.WriteLine($"[普通模式] Error: {ex.Message}");
                }

                //RAG 调用 (注入上下文)
                System.Console.WriteLine($"[系统检索到的上下文]:\n{context}\n");
                List<ChatMessage> ragMessages = new List<ChatMessage>
                {
                    new ChatMessage(ChatRole.System, $"你是一个非常优秀的人工智能助手，请根据提供的相关联内容进行简单回复。不要回答与相关联内容无关的答复。相关内容如下：{context}"),
                    new ChatMessage(ChatRole.User, inputText)
                };
                ChatResponse ragResponse = new ChatResponse();
                try
                {
                    ragResponse = await funClient.GetResponseAsync(ragMessages);

                    var ragMessageContent = ragResponse.Messages?.LastOrDefault()?.Text;
                    if (ragMessageContent != null)
                    {
                        ragMessages.Add(new ChatMessage(ChatRole.Assistant, ragMessageContent));
                    }
                }
                catch (Exception ex)
                {
                    System.Console.WriteLine($"[RAG模式] Error: {ex.Message}");
                }

                Console.WriteLine("=================================================");
                Console.WriteLine("【普通模式回答 (基于模型自有知识)】");
                var normalText = normalResponse.Messages?.LastOrDefault()?.Text ?? "无回复";
                Console.WriteLine(normalText);

                Console.WriteLine("\n-------------------------------------------------");
                Console.WriteLine("【RAG 模式回答 (基于检索增强知识)】");
                var ragText = ragResponse.Messages?.LastOrDefault()?.Text ?? "无回复";
                Console.WriteLine(ragText);
                Console.WriteLine($"\n[本次检索到的上下文]: {context}");

                Console.WriteLine("=================================================\n");
            }
        }
    }
}
