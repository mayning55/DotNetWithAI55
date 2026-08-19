using System;
using Models;

namespace Contracts.ApplicationInterfaces;
/// <summary>
/// 面向交互应用输入的文本进行处理数据，访问请求、参数验证、业务逻辑检索数据
/// </summary>
public interface IVectorSearchService
{
    Task<OperationResult> AddTextsAsync(string collectionName,List<string> texts);
    Task<List<SearchResult>> HybridQueryAsync(string collectionName,string queryText, int limit);
    Task<List<SearchResult>> DenseQueryAsync(string collectionName,string queryText, int limit );
    Task<List<SearchResult>> SparseQueryAsync(string collectionName,string queryText, int limit );
}
