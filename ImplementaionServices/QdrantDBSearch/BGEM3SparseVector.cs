using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Models;

namespace ImplementaionServices.QdrantDBSearch;

public class BGEM3SparseVector
{
    private static readonly string ApiUrl = "http://127.0.0.1:8000/embeddings/sparse";
    private readonly HttpClient httpClient;
    private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true, // 忽略大小写
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower // 对应 Python 的 snake_case
    };
    public BGEM3SparseVector(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }
    public async Task<SparseEmbeddingResponse> GetSparseVectorAsync(string text)
    {

        var requestBody = new EmbeddingRequest { Text = text };

        //  序列化为 JSON
        string jsonContent = JsonSerializer.Serialize(requestBody, Options);
        var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

        // 发送 POST 请求
        // HttpClient 应该是单例或通过 IHttpClientFactory 注入更好。这里是本机测试。

        try
        {
            HttpResponseMessage response = await httpClient.PostAsync(ApiUrl, content);

            response.EnsureSuccessStatusCode();

            // 读取响应内容并反序列化
            var responseBody = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<SparseEmbeddingResponse>(responseBody, Options);

            return result;
        }
        catch (HttpRequestException e)
        {
            // 处理网络错误
            Console.WriteLine($"请求出错: {e.Message}");
            throw;
        }
        catch (JsonException e)
        {
            // 处理 JSON 解析错误
            Console.WriteLine($"JSON 解析出错: {e.Message}");
            throw;
        }

    }
    /// <summary>
    /// 基于内容哈希生成id
    /// </summary>
    /// <param name="text"></param>
    /// <returns></returns>
    public ulong GetDeterministicId(string text)
    {
        using var sha1 = SHA1.Create();
        byte[] hash = sha1.ComputeHash(System.Text.Encoding.UTF8.GetBytes(text));
        //转为 ulong
        return BitConverter.ToUInt64(hash, 0);
    }
}
