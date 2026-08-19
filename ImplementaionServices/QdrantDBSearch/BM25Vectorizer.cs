using System;
using System.Security.Cryptography;
using Qdrant.Client.Grpc;

namespace ImplementaionServices.QdrantImplementaions;

/// <summary>
/// 模拟稀疏向量生成，
/// !!!!!!限制：仅当次生成有效。=。=
/// 下面为AI帮忙生成。实际情况应直接使用大模型生成。
/// 
/// </summary>
public class BM25Vectorizer
{
    private const float K1 = 1.2f;
    private const float B = 0.75f;

    // 语料库统计信息
    private int _totalDocs = 0;
    private readonly Dictionary<string, int> _docFrequency = new Dictionary<string, int>(); // 包含该词的文档数 (DF)

    // 文档长度统计（用于计算平均文档长度）
    private long _totalDocLength = 0;

    /// <summary>
    /// 将文档加入语料库以统计全局信息 (IDF)
    /// </summary>
    public void AddDocumentToCorpus(string text)
    {
        _totalDocs++;

        // 简单分词
        var tokens = SimpleTokenizer(text);
        _totalDocLength += tokens.Count;

        // 统计 DF: 每个词在当前文档中只计一次
        var uniqueTokens = new HashSet<string>(tokens);
        foreach (var token in uniqueTokens)
        {
            if (!_docFrequency.ContainsKey(token))
                _docFrequency[token] = 0;
            _docFrequency[token]++;
        }
    }

    /// <summary>
    /// 计算单个文档的 BM25 稀疏向量
    /// </summary>
    public SparseVector GetVector(string text)
    {
        var tokens = SimpleTokenizer(text);
        var termFreq = new Dictionary<string, int>();

        // 统计当前文档的词频 (TF)
        foreach (var token in tokens)
        {
            if (!termFreq.ContainsKey(token))
                termFreq[token] = 0;
            termFreq[token]++;
        }

        // 计算 BM25 分数
        var sparseVector = new SparseVector();
        float avgDocLength = _totalDocs == 0 ? 0 : (float)_totalDocLength / _totalDocs;

        foreach (var kvp in termFreq)
        {
            string term = kvp.Key;
            int tf = kvp.Value;

            // 计算 IDF
            // 公式：log((N - df + 0.5) / (df + 0.5) + 1)
            float df = _docFrequency.ContainsKey(term) ? _docFrequency[term] : 0;
            float idf = (float)Math.Log((_totalDocs - df + 0.5f) / (df + 0.5f) + 1.0f);

            // 计算归一化 TF (BM25 分子部分)
            float numerator = tf * (K1 + 1);

            // 计算长度归一化 (BM25 分母部分)
            float denominator = tf + K1 * (1 - B + B * (tokens.Count / (avgDocLength + 0.0001f))); // 加小数防止除0

            float score = idf * (numerator / denominator);

            // 只有分数大于 0 才加入稀疏向量（优化存储和计算）
            if (score > 0)
            {
                sparseVector.Indices.Add(HashTokenToUint(term)); // 将词转换为 uint 索引
                sparseVector.Values.Add(score);
            }
        }

        return sparseVector;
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

    // 简单的字符串转哈希，作为稀疏向量的索引
    private uint HashTokenToUint(string token)
    {
        return (uint)Math.Abs(token.GetHashCode());
    }

    // 简单分词器
    private List<string> SimpleTokenizer(string text)
    {
        var rawTokens = text.ToLower()
        .Split(new char[] { ' ', ',', '.', '!', '?', ';', ':', '(', ')', '\t', '\n', '\r' },
               StringSplitOptions.RemoveEmptyEntries);

        // 2. 过滤停用词
        var filteredTokens = rawTokens
             .Where(token =>
                 !EnglishStopWord.Contains(token) &&
                 !ChineseStopWord.Contains(token))
            .ToList();

        return filteredTokens;
    }


    // 英文停用词（部分示例）
    public readonly HashSet<string> EnglishStopWord = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "a", "an", "the", "and", "or", "but", "is", "are", "was", "were", "be", "been", "being",
        "have", "has", "had", "do", "does", "did", "will", "would", "should", "can", "could",
        "i", "you", "he", "she", "it", "we", "they", "my", "your", "his", "her", "its", "our", "their",
        "this", "that", "these", "those", "for", "to", "of", "in", "on", "at", "by", "with"
    };

    // 中文停用词（部分示例）
    public readonly HashSet<string> ChineseStopWord = new HashSet<string>()
    {
        "的", "了", "在", "是", "我", "有", "和", "就", "不", "人", "都", "一", "一个", "上", "也", "很", "到", "说", "要", "去", "你", "会", "着", "没有", "看", "好", "自己", "这",
        "一下", "一些", "一切", "一则", "一天", "一定", "一方面", "一旦", "一时", "一来", "一样", "一次", "一片", "一直", "一致", "一般", "一起", "一边", "一面", "万一"
    };

}
