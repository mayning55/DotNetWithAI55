using Contracts.QdrantInterfaces;
using Microsoft.Extensions.Logging;
using Models;
using Qdrant.Client;
using Qdrant.Client.Grpc;


namespace ImplementaionServices.QdrantImplementaions;
/// <summary>
/// Qdrant数据接口实现
/// </summary>
public class QdrantHybridSearchService : IQdrantHybridSearch
{
    private readonly QdrantClient client;
    private readonly ILogger<QdrantHybridSearchService> logger;
    public QdrantHybridSearchService(QdrantClient client, ILogger<QdrantHybridSearchService> logger)
    {
        this.client = client;
        this.logger = logger;
    }
    #region 集合
    ///////////////////////////////// Collection
    /// 
    /// <summary>
    /// 集合是否已经存在
    /// https://api.qdrant.tech/api-reference/collections/collection-exists
    /// </summary>
    /// <param name="collectionName"></param>
    /// <returns></returns>
    async Task<bool> IQdrantHybridSearch.CollectionExistsAsync(string collectionName)
    {
        bool exists = await client.CollectionExistsAsync(collectionName);
        logger.LogInformation(exists ? $"{collectionName}集合已经存在" : "Collection 不存在，正在创建...");
        return exists;
    }
    /// <summary>
    /// 创建新的集合
    /// https://api.qdrant.tech/api-reference/collections/create-collection
    /// </summary>
    /// <param name="collectionName"></param>
    /// <param name="denseVectorSize"></param>
    /// <param name="sparseVectorName"></param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    async Task<bool> IQdrantHybridSearch.CreateCollectionAsync(string collectionName, ulong denseVectorSize)
    {
        try
        {
            // Dense向量配置,默认Cosine
            var vectorsConfig = new VectorParamsMap
            {
                Map = {
                    ["dense"] = new VectorParams
                    {
                        Size = denseVectorSize,
                        Distance = Distance.Cosine
                    }
                }
            };
            // Sparse向量配置
            var sparseVectorsConfig = new SparseVectorConfig
            {
                Map = {

                        { "sparse", new SparseVectorParams
                            {
                                // Index = new SparseIndexConfig
                                // {
                                //     OnDisk = false,
                                // }, //过时了
                                Modifier = Modifier.Idf
                            }
                        }
                     }
            };

            await client.CreateCollectionAsync(
                collectionName: collectionName,
                vectorsConfig: vectorsConfig,
                sparseVectorsConfig: sparseVectorsConfig
                );
            logger.LogInformation($"集合：{collectionName} 创建完成！");
            return true;
        }
        catch (Exception)
        {
            logger.LogInformation("集合创建失败！");
            return false;
        }
    }
    /// <summary>
    /// 删除集合
    /// https://api.qdrant.tech/api-reference/collections/delete-collection
    /// </summary>
    /// <param name="collectionName"></param>
    /// <returns></returns>
    async Task<bool> IQdrantHybridSearch.DeleteCollectionAsync(string collectionName)
    {
        try
        {
            await client.DeleteCollectionAsync(collectionName);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    #endregion
    #region 点向量
    ///////////////////////////// Vector Point    
    /// <summary>
    /// 添加点
    /// https://api.qdrant.tech/api-reference/points/upsert-points
    /// </summary>
    /// <param name="collectionName"></param>
    /// <param name="pointsList"></param>
    /// <returns></returns>
    async Task<bool> IQdrantHybridSearch.UpsertPointsAsync(string collectionName, List<PointStruct> pointsList)
    {
        logger.LogInformation("开始生成测试数据...");
        try
        {
            await client.UpsertAsync(collectionName: collectionName, points: pointsList);

            return true;
        }
        catch (Exception)
        {
            logger.LogInformation("数据保存失败！");
            return false;
        }
    }
    #endregion
    #region 检索

    /// <summary>
    /// 混合检索。
    /// </summary>
    /// <param name="collectionName"></param>
    /// <param name="queryText"></param>
    /// <param name="limit">最终返回的结果数量</param>
    /// <param name="fusionAlgorithm">融合算法</param>
    /// <returns></returns>
    /// <exception cref="NotImplementedException"></exception>
    async Task<List<SearchResult>> IQdrantHybridSearch.HybridSearchAsync(string collectionName, float[] denseVector, (float, uint)[] sparseVector, int limit)
    {
        logger.LogInformation("开始进行检测测试... ...");
        var results = new List<SearchResult>();
        try
        {
            // 构建 Prefetch 列表
            var prefetchQueries = new List<PrefetchQuery> {
                    new() {
                    Query = sparseVector,
                        Using = "sparse",
                        Limit = 50
                    },
                    new() {
                    Query = denseVector,
                        Using = "dense",
                        Limit = 50
                    }
                };
            // 查询结果
            var response = await client.QueryAsync(
                    collectionName: collectionName,
                    prefetch: prefetchQueries,
                    query: Fusion.Rrf,
                    limit: (ulong)limit
                );
            for (int i = 0; i < (int)limit; i++)
            {
                SearchResult sr = new SearchResult();
                sr.Id = (UInt64)response[i].Id.Num;
                sr.Score = response[i].Score;
                sr.PayloadText = response[i].Payload["original_text"].StringValue;
                results.Add(sr);

            }
            return results;
        }
        catch (Exception)
        {
            return results;
        }
    }
    /// <summary>
    /// 稠密向量检索
    /// </summary>
    /// <param name="collectionName"></param>
    /// <param name="denseVector"></param>
    /// <param name="limit"></param>
    /// <returns></returns>
    async Task<List<SearchResult>> IQdrantHybridSearch.DenseQueryAsync(string collectionName, float[] denseVector, int limit)
    {
        var response = await client.QueryAsync($"{collectionName}", denseVector, usingVector: "dense", limit: (ulong)limit);
        var searchResults = new List<SearchResult>();
        if (response.Count > 0)
        {
            for (int i = 0; i < (response.Count < limit ? response.Count : limit); i++)
            {
                SearchResult sr = new SearchResult();
                sr.Id = (UInt64)response[i].Id.Num;
                sr.Score = response[i].Score;
                sr.PayloadText = response[i].Payload["original_text"].StringValue;
                searchResults.Add(sr);
            }
        }
        return searchResults;
    }
    /// <summary>
    /// 稀疏向量检索
    /// !!!!!!限制：仅当次生成有效。=。=
    /// </summary>
    /// <param name="collectionName"></param>
    /// <param name="sparseVector"></param>
    /// <param name="limit"></param>
    /// <returns></returns>
    async Task<List<SearchResult>> IQdrantHybridSearch.SparseQueryAsync(string collectionName, (float, uint)[] sparseVector, int limit)
    {
        var response = await client.QueryAsync($"{collectionName}", sparseVector, usingVector: "sparse", limit: (ulong)limit);
        var searchResults = new List<SearchResult>();
        if (response.Count > 0)
        {
            for (int i = 0; i < (response.Count < (int)limit ? response.Count : limit); i++)
            {
                SearchResult sr = new SearchResult();
                sr.Id = (UInt64)response[i].Id.Num;
                sr.Score = response[i].Score;
                sr.PayloadText = response[i].Payload["original_text"].StringValue;
                searchResults.Add(sr);
            }
        }

        return searchResults;
    }
}
    #endregion