using Contracts.ApplicationInterfaces;
using Contracts.QdrantInterfaces;
using ImplementaionServices.QdrantDBSearch;
using ImplementaionServices.QdrantImplementaions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Models;
using Qdrant.Client.Grpc;

namespace ImplementaionServices.ApplicationImplementaions;

public class VectorSearchService : IVectorSearchService
{

    private readonly IQdrantHybridSearch qdrantService;
    private readonly BGEM3SparseVector bGEM3SparseVector;
    private readonly IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator;
    private readonly ILogger<VectorSearchService> logger;

    public VectorSearchService(IQdrantHybridSearch qdrantService, BGEM3SparseVector bGEM3SparseVector, IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator, ILogger<VectorSearchService> logger)
    {
        this.qdrantService = qdrantService;
        this.bGEM3SparseVector = bGEM3SparseVector;
        this.embeddingGenerator = embeddingGenerator;
        this.logger = logger;
    }

    public async Task<OperationResult> AddTextsAsync(string collectionName, List<string> texts)
    {
        if (texts == null || texts.Count == 0)
        {
            return new OperationResult { Success = false, Message = "文本列表不能为空。" };
        }

        try
        {
            // var bm25 = new BM25Vectorizer(); //临时方法模拟稀疏向量生成
            // foreach (var text in texts)
            // {
            //     bm25.AddDocumentToCorpus(text);
            // }

            var points = new List<PointStruct>();
            for (int i = 0; i < texts.Count; i++)
            {
                var textToembedding = await embeddingGenerator.GenerateAsync(texts[i]);
                //var sparseVec = bm25.GetVector(texts[i]);
                var bGEM3sparseVec = await bGEM3SparseVector.GetSparseVectorAsync(texts[i]);
                var sourceIndices = bGEM3sparseVec.Indices;
                var sourceValues = bGEM3sparseVec.Values;
                var sparseVec = new SparseVector();
                sparseVec.Indices.AddRange(sourceIndices.Select(id => (uint)id));
                sparseVec.Values.AddRange(sourceValues);

                var point = new PointStruct
                {
                    //Id = bm25.GetDeterministicId(texts[i]),
                    Id = bGEM3SparseVector.GetDeterministicId(texts[i]),
                    Vectors = new Dictionary<string, Vector>
                    {
                        ["dense"] = textToembedding.Vector.ToArray(),
                        ["sparse"] = new Vector { Sparse = sparseVec }
                    },
                    Payload = { ["original_text"] = texts[i] }
                };
                points.Add(point);
            }

            await qdrantService.UpsertPointsAsync(collectionName, points);

            logger.LogInformation("数据保存完成，数量：{Count}", texts.Count);
            return new OperationResult { Success = true, Message = "文本添加成功", Count = texts.Count };
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "添加文本时发生错误");
            return new OperationResult { Success = false, Message = $"处理失败: {ex.Message}" };
        }
    }
    public async Task<List<SearchResult>> HybridQueryAsync(string collectionName, string queryText, int limit)
    {
        return await ExecuteQueryAsync(collectionName, queryText, limit, async (col, text, limit) =>
        {
            var dense = GenerateDenseVector(text);
            var sparse = await GenerateSparseVectorAsync(text);
            return await qdrantService.HybridSearchAsync(col, dense, sparse, limit);
        });
    }
    public async Task<List<SearchResult>> DenseQueryAsync(string collectionName, string queryText, int limit)
    {
        return await ExecuteQueryAsync(collectionName, queryText, limit, async (col, text, limit) =>
        {
            var dense = GenerateDenseVector(text);
            return await qdrantService.DenseQueryAsync(col, dense, limit);
        });
    }
    public async Task<List<SearchResult>> SparseQueryAsync(string collectionName, string queryText, int limit)
    {
        return await ExecuteQueryAsync(collectionName, queryText, limit, async (col, text, limit) =>
         {
             var sparse = await GenerateSparseVectorAsync(text);
             return await qdrantService.SparseQueryAsync(col, sparse, limit);
         });
    }

    private async Task<List<SearchResult>> ExecuteQueryAsync(
            string collectionName,
            string queryText,
            int? limit,
            Func<string, string, int, Task<List<SearchResult>>> qdrantAction)
    {
        // 统一校验
        int actualLimit = (limit.HasValue && limit.Value > 0) ? limit.Value : 3;
        if (string.IsNullOrWhiteSpace(queryText)) return new List<SearchResult>();

        // 执行具体的查询逻辑（
        return await qdrantAction(collectionName, queryText, actualLimit);
    }

    private float[] GenerateDenseVector(string queryText)
    {
        // 调用 AI 模型生成向量
        var embeddingResult = embeddingGenerator.GenerateAsync(queryText).GetAwaiter().GetResult();
        return embeddingResult.Vector.ToArray();
    }
    private async Task<(float, uint)[]> GenerateSparseVectorAsync(string queryText)
    {
        //模拟临时生成
        //!!!!!!限制：仅当次生成有效。=。=
        // var bm25 = new BM25Vectorizer();

        // var qdrantSparseObj = bm25.GetVector(queryText);

        // var sparseVector = new (float, uint)[qdrantSparseObj.Indices.Count];
        // for (int i = 0; i < qdrantSparseObj.Indices.Count; i++)
        // {
        //     sparseVector[i] = (qdrantSparseObj.Values[i], (uint)qdrantSparseObj.Indices[i]);
        // }
        var bGEM3sparseVec = await bGEM3SparseVector.GetSparseVectorAsync(queryText);
        var sourceSearchIndices = bGEM3sparseVec.Indices;
        var sourceSearchValues = bGEM3sparseVec.Values;
        var sparseVector = new (float, uint)[sourceSearchIndices.Count];
        for (int i = 0; i < sourceSearchIndices.Count; i++)
        {
            sparseVector[i] = (sourceSearchValues[i], (uint)sourceSearchIndices[i]);
        }

        return sparseVector;
    }

}
