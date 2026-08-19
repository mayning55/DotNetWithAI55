using Contracts.QdrantInterfaces;
using ImplementaionServices;
using ImplementaionServices.QdrantDBSearch;
using ImplementaionServices.QdrantImplementaions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qdrant.Client.Grpc;


namespace TextToEmbeddingBothDemo;

class Program
{
    static async Task Main(string[] args)
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets<Program>().Build();

        var services = new ServiceCollection();
        var serviceProvider = DemoConfigureServices.AIConfigureServices(services, configuration);
        var qdrantService = serviceProvider.GetRequiredService<IQdrantHybridSearch>();
        var embeddingGenerator = serviceProvider.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
        var bGEM3SparseVector = serviceProvider.GetRequiredService<BGEM3SparseVector>();

        const string collectionName = "testcollection";


        #region 准备测试
        // 集合创建
        bool exists = await qdrantService.CollectionExistsAsync($"{collectionName}");
        if (!exists)
        {
            await qdrantService.CreateCollectionAsync($"{collectionName}", 2048);
        }
        #endregion
        var documents = new List<string>
        {
            "土豆",
            "西瓜",
            "搜索引擎",
            "今天的天气如何？",
            "what's the day today?"
        };
        // var bm25 = new BM25Vectorizer();//临时方法模拟稀疏向量生成
        // foreach (var doc in documents)
        // {
        //     bm25.AddDocumentToCorpus(doc);
        // }
        var points = new List<PointStruct>();
        int cnt = 0;
        for (int i = 0; i < documents.Count; i++)
        {
            // 调用AI模型生成稠密向量 (Dense Vector):
            var textToembedding = await embeddingGenerator.GenerateAsync(documents[i]);
            // 模拟稀疏向量（Sparse Vector）
            //var sparseVec = bm25.GetVector(documents[i]);
            // BGM3稀疏向量（Sparse Vector）
            var bGEM3sparseVec = await bGEM3SparseVector.GetSparseVectorAsync(documents[i]);
            var sourceIndices = bGEM3sparseVec.Indices;
            var sourceValues = bGEM3sparseVec.Values;
            var sparseVec = new SparseVector();
            sparseVec.Indices.AddRange(sourceIndices.Select(id => (uint)id));
            sparseVec.Values.AddRange(sourceValues);

            var point = new PointStruct
            {
                Id = bGEM3SparseVector.GetDeterministicId(documents[i]),
                Vectors = new Dictionary<string, Vector>
                {
                    ["dense"] = textToembedding.Vector.ToArray(),
                    ["sparse"] = new Vector
                    {
                        Sparse = sparseVec
                    }
                },
                Payload = { ["original_text"] = documents[i] }
            };
            cnt++;
            points.Add(point);

        }

        if (await qdrantService.UpsertPointsAsync($"{collectionName}", points))
        {
            System.Console.WriteLine($"保存{cnt}条数据");
        }
        /*
        #region 测试数据
        // 生成测试数据
        var documents = new List<string>
        {
            // --- 语义相似测试集（测试 Dense Vector） ---
            "深度学习是机器学习的一个子集，它使用多层神经网络来模拟人脑的学习过程。",
            "神经网络算法通过调整节点之间的权重来识别数据中的复杂模式。",
            "人工智能正在迅速改变我们的生活方式，从自动驾驶到智能家居。",

            // --- 关键词匹配测试集（测试 Sparse Vector/BM25） ---
            "Python 语言拥有丰富的库，如 TensorFlow 和 PyTorch，非常适合开发深度学习应用。",
            "在使用 C# 进行 .NET 开发时，可以利用 ML.NET 库来构建机器学习模型。",
            "Qdrant 是一个高性能的向量搜索引擎，常用于 RAG（检索增强生成）系统中。",

            // // --- 混合干扰/长尾测试集 ---
            "今天北京的天气非常好，适合去公园散步，阳光明媚。",
            "我想买一台新的笔记本电脑，用来打 3A 游戏大作，显卡性能很重要。",
            "番茄炒蛋是一道非常经典的家常菜，做法简单，营养美味。",

            // --- 代码/特殊格式测试集 ---
            "def train_model():\n  model = Sequential()\n  model.add(Dense(128, input_dim=64))\n  return model",

            // --- 潜在的“陷阱”文本 ---
            "传统的搜索引擎主要基于关键词匹配，而现代向量搜索基于语义理解。",
            // --- 极端 Dense 案例：同义词替换，无关键词重叠 ---
            // 语义极其相关，但没有一个字是一样的。"苹果公司的最新手机" ？
            "iPhone 17 Pro Max 搭载了 A19 仿生芯片，拥有热锻铝金属一体成型机身，是 XX 科技巨头目前的旗舰产品。",

            // --- 极端 Sparse 案例：生僻专有名词/型号 ---
            // "X-999" 这种乱码般的型号没有语义意义，但 BM25 只要匹配到型号就可以。Dense 向量会把它和其他“产品”混在一起。
            "本产品适用于 X-999 型号工业机器人，替换零件编号为 Part-ABC-123。",

            // --- 极端对抗案例：语义相似，但其实是反义词/干扰 ---
            // Dense 向量可能会认为这和“深度学习”很像（都是关于 AI 的描述），但 BM25 知道它没有关键词。
            "我们坚决反对使用深度学习技术来解决这个简单的排序问题，因为那完全是杀鸡用牛刀。",

            // 其它
            "人工智能正在改变我们的生活方式，从智能手机到自动驾驶汽车。",
            "意大利面的种类繁多，包括通心粉、意大利面和千层面。",
            "川菜以麻辣著称，是中国八大菜系中非常受欢迎的一种。",
            "咖啡豆的烘焙程度决定了咖啡最终的酸度、苦度和香气。",
            "马尔代夫清澈的海水和白色沙滩使其成为蜜月旅行的首选地。",
            "中国书法不仅仅是文字的记录，更是一种线条的艺术。"
        };
        */
        #region 检索测试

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
                var embeddingResult = await embeddingGenerator.GenerateAsync(inputText);
                var denseVector = embeddingResult.Vector.ToArray();
                // bm25模拟
                // var qdrantSparseObj = bm25.GetVector(inputText);
                // var sparseVector = new (float, uint)[qdrantSparseObj.Indices.Count];
                // for (int i = 0; i < qdrantSparseObj.Indices.Count; i++)
                // {
                //     sparseVector[i] = (qdrantSparseObj.Values[i], (uint)qdrantSparseObj.Indices[i]);
                // }
                // BGEM3生成
                var bGEM3sparseVec = await bGEM3SparseVector.GetSparseVectorAsync(inputText);
                var sourceSearchIndices = bGEM3sparseVec.Indices;
                var sourceSearchValues = bGEM3sparseVec.Values;
                var sparseVector = new (float, uint)[sourceSearchIndices.Count];
                for (int i = 0; i < sourceSearchIndices.Count; i++)
                {
                    sparseVector[i] = (sourceSearchValues[i], (uint)sourceSearchIndices[i]);
                }
                var hybridResult = await qdrantService.HybridSearchAsync(collectionName, denseVector, sparseVector, 10);
                var denseResult = await qdrantService.DenseQueryAsync(collectionName, denseVector, 10);
                var sparseResult = await qdrantService.SparseQueryAsync(collectionName, sparseVector, 10);
                System.Console.WriteLine("================混合检索得出结果如下：");
                foreach (var res in hybridResult)
                {
                    System.Console.WriteLine($"查询结果: {res.Id},相似性：{res.Score},内容：{res.PayloadText}");
                }

                System.Console.WriteLine("================Desce检索结果如下：");
                foreach (var res in denseResult)
                {
                    System.Console.WriteLine($"查询结果: {res.Id},相似性：{res.Score},内容：{res.PayloadText}");
                }
                System.Console.WriteLine("================Sparse检索结果如下：");
                foreach (var res in sparseResult)
                {
                    System.Console.WriteLine($"查询结果: {res.Id},相似性：{res.Score},内容：{res.PayloadText}");
                }
            }

        }
        #endregion


    }
}
