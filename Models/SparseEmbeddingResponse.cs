using System;
using System.Text.Json.Serialization;

namespace Models;

public class SparseEmbeddingResponse
{
   [JsonPropertyName("indices")]
    public List<int> Indices { get; set; } = new List<int>(); // 必须是整数列表

    [JsonPropertyName("values")]
    public List<float> Values { get; set; } = new List<float>(); // 必须是浮点列表
}
