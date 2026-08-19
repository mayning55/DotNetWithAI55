using System;

namespace Models;

public class SearchResult
{
    public UInt64 Id { get; set; }
    public float Score { get; set; } // 融合后的最终得分
    public string PayloadText { get; set; } = string.Empty;
    // 可以添加更多从 Payload 中提取的信息
}
