using System;
using System.Text.Json.Serialization;

namespace Models;

public class EmbeddingRequest
{
    [JsonPropertyName("text")]
    public string Text { get; set; }
}
