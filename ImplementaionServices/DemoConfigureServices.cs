using System.ClientModel;
using ImplementaionServices.QdrantImplementaions;
using Contracts.QdrantInterfaces;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using OpenTelemetry.Trace;
using Qdrant.Client;
using Contracts.ApplicationInterfaces;
using ImplementaionServices.ApplicationImplementaions;
using Contracts.LocalDBInterfaces;
using ImplementaionServices.LocalDBTools;
using Microsoft.EntityFrameworkCore;
using ImplementaionServices.ToolsCallingService;
using ImplementaionServices.QdrantDBSearch;

namespace ImplementaionServices;

public static class DemoConfigureServices
{
    public static IServiceProvider AIConfigureServices(this IServiceCollection services, IConfiguration configuration)
    {

        // AI模型配置
        var APIKey = configuration["AIKey"] ?? throw new Exception("APIKey获取异常！");
        var url = "https://open.bigmodel.cn/api/paas/v4";
        var model = "glm-5.2";
        var embeddingModel = "embedding-3";

        // Embedding配置
        IEmbeddingGenerator<string, Embedding<float>> embeddClient =
        new OpenAI.Embeddings.EmbeddingClient(embeddingModel, new ApiKeyCredential(APIKey),
                        new OpenAI.OpenAIClientOptions() { Endpoint = new Uri(url) })
                                .AsIEmbeddingGenerator();
        IDistributedCache cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));//缓存
        IEmbeddingGenerator<string, Embedding<float>> embeddingClient = new EmbeddingGeneratorBuilder<string, Embedding<float>>(embeddClient)
                        .UseDistributedCache(cache)
                        .Build();

        // Chat AI配置
        IChatClient client = new ChatClient(model, new ApiKeyCredential(APIKey),
            new OpenAI.OpenAIClientOptions() { Endpoint = new Uri(url) }).AsIChatClient();
        //缓存
        IDistributedCache cacheChat = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));

        //配置OpenTelemetry输出
        var sourceName = Guid.NewGuid().ToString();
        var tracerProvider = OpenTelemetry.Sdk.CreateTracerProviderBuilder()
            .AddSource(sourceName)
            .AddConsoleExporter()
            .Build();
        IChatClient funClient = new ChatClientBuilder(client)
                .UseFunctionInvocation()
                .UseDistributedCache(cache)
                .UseOpenTelemetry(sourceName: sourceName, configure: c => c.EnableSensitiveData = true) //Telemetry监控
                .Build();

        // 注册服务        
        services.AddSingleton<IChatClient>(funClient);
        services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(embeddingClient);
        services.AddScoped<BGEM3SparseVector>();
        services.AddHttpClient<BGEM3SparseVector>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);//超时
        });
        var qdclient = new QdrantClient(host: "localhost", port: 6334, apiKey: "");
        services.AddSingleton(qdclient);
        services.AddTransient<IQdrantHybridSearch, QdrantHybridSearchService>();
        services.AddScoped<IVectorSearchService, VectorSearchService>();

        services.AddTransient<ISqlGeneratorService, GenerateSqlFromNaturalLanguage>();
        var connectionString = configuration["DefaultConnection"] ?? throw new Exception("数据库连接异常！");
        services.AddDbContext<LcContext>(options =>
                options.UseSqlServer(connectionString));
        var orderConnectionString = configuration["OrderDemoConnection"] ?? throw new Exception("数据库连接异常！");
        services.AddDbContext<OrderDbContext>(options =>
                options.UseSqlServer(orderConnectionString));

        services.AddScoped<DBSchemaExtractor>();
        services.AddScoped<ExecuteQuery>();
        services.AddScoped<OrderDbService>();

        services.AddLogging(loggingBuilder =>
            {
                loggingBuilder.AddConsole();
                loggingBuilder.SetMinimumLevel(LogLevel.Information);
            });

        return services.BuildServiceProvider();
    }
}
