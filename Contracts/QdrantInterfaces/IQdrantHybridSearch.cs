using Models;
using Qdrant.Client.Grpc;

namespace Contracts.QdrantInterfaces;
/// <summary>
/// 面向Qdrant数据库操作
/// 更多相关操作，参阅：https://api.qdrant.tech/api-reference
/// </summary>
public interface IQdrantHybridSearch
{
    // Collection
    Task<bool> CreateCollectionAsync(string collectionName, UInt64 denseVectorSize);
    Task<bool> DeleteCollectionAsync(string collectionName);
    Task<bool> CollectionExistsAsync(string collectionName);

    // Vector Point
    Task<bool> UpsertPointsAsync(string collectionName, List<PointStruct> pointsList);
    
    // Search混合查询,默认Rrf
    Task<List<SearchResult>> HybridSearchAsync(
            string collectionName,
            float[] denseVector,
            (float, uint)[] sparseVector,
            int limit
                );
    Task<List<SearchResult>> DenseQueryAsync(string collectionName, float[] denseVector, int limit);
    Task<List<SearchResult>> SparseQueryAsync(string collectionName, (float, uint)[] sparseVector, int limit);

}
