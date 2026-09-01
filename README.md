

# DotNetWithAI55

**基于 `Microsoft.Extensions.AI` 的 .NET AI 应用Demo**

Chat · Tools Calling · RAG · 混合检索（Dense + Sparse） · Text-to-SQL · Web API

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-14.0-239120)](https://learn.microsoft.com/dotnet/cs
[![Microsoft.Extensions.AI](https://img.shields.io/badge/Microsoft.Extensions.AI-Abstraction-blueviolet)](https://learn.microsoft.com/dotnet/ai/)
[![Qdrant](https://img.shields.io/badge/Qdrant-VectorDB-DC382D)](https://qdrant.tech/)
[![BGE-M3](https://img.shields.io/badge/BGE--M3-Sparse%20Vector-FF6F00)](https://huggingface.co/BAAI/bge-m3)
[![OpenTelemetry](https://img.shields.io/badge/OpenTelemetry-Tracing-4255B4)](https://opentelemetry.io/)



---

## 📖 项目简介

**DotNetWithAI55** 是一个学习型多项目解决方案，演示如何基于微软新一代 AI 抽象层
[`Microsoft.Extensions.AI`](https://learn.microsoft.com/dotnet/ai/)（`IChatClient` / `IEmbeddingGenerator`）
在 .NET 中构建完整的 AI 应用，涵盖：

- 💬 **基础对话**：对接智谱 GLM 的 OpenAI 兼容端点（`glm-5.2`）
- 🔧 **工具调用（Tools / Function Calling）**：让大模型调用本地函数、生成订单、查天气、换汇
- 🧠 **RAG（检索增强生成）**：基于 Qdrant 向量库 + Embedding 检索上下文再回答
- 🔍 **混合检索（Hybrid Search）**：同时使用 **稠密向量 + BGE-M3 稀疏向量**
- 🗄️ **Text-to-SQL**：读取本地数据库 Schema，让大模型生成 SQL 并执行
- 🌐 **Web API 集成**：ASP.NET Core Minimal API 形式暴露 AI 能力
- 📊 **可观测性**：OpenTelemetry 调用链追踪、Token 用量统计、`IDistributedCache` 缓存

> 代码中带有大量中文注释，适合作为 `.NET + AI` 的入门参考工程。

---

## 🧰 技术栈

| 类别 | 技术 |
| --- | --- |
| 语言 / 运行时 | C# 14 / .NET 10 |
| AI 抽象层 | `Microsoft.Extensions.AI`、`Microsoft.Extensions.AI.OpenAI` |
| LLM | 智谱 GLM（OpenAI 兼容端点 `https://open.bigmodel.cn/api/paas/v4`，模型 `glm-5.2`） |
| 向量数据库 | Qdrant（`Qdrant.Client.Grpc`，Docker 部署） |
| Embedding | 稠密向量（模型生成）+ 稀疏向量（BGE-M3 via Python FastAPI） |
| 函数调用 | `AIFunctionFactory` / `UseFunctionInvocation()` |
| 缓存 | `IDistributedCache` / `MemoryDistributedCache` |
| 可观测性 | OpenTelemetry（`AddSource` + Console Exporter） |
| 密钥管理 | .NET User Secrets（`AddUserSecrets`） |
| Web 框架 | ASP.NET Core（WebAppAPIDemo） |
| Python 服务 | FastAPI + FlagEmbedding（BGE-M3 稀疏向量生成） |

---

## 📁 项目结构
DotNetWithAI55/
├── generator_sparse_vector.py # BGE-M3 稀疏向量生成服务
├── 简单的调用Demo
│ ├── DotNetWithAIDemo/ # ① 基础聊天 Demo（Chat + 缓存 + OTel + 流式）
│ ├── ToolsCallingDemo/ # ② 工具调用 Demo（本地函数链式调用 + 参数补全）
│ ├──RAGDemo/ # ③ RAG Demo（Qdrant 检索 + 上下文注入）
│ ├──TextToEmbeddingBothDemo/ # ④ 混合检索 Demo（Dense + BGE-M3 Sparse）
│ └──WebAppAPIDemo/ # ⑤ ASP.NET Core Web API 集成
│
├── Contracts/ # 接口契约层
│ ├── ApplicationInterfaces/ # 应用层接口（IVectorSearchService 等）
│ ├── LocalDBInterfaces/ # 本地数据库接口
│ └── QdrantInterfaces/ # Qdrant 向量库接口（IQdrantHybridSearch 等）
│
├── ImplementaionServices/ # 实现层
│ ├── LocalDBTools/ # 本地数据库工具（Schema 提取 / SQL 执行）
│ ├── QdrantDBSearch/ # Qdrant 检索实现
│ ├── ToolsCallingService/ # 工具调用服务（SQL 生成等）
│ ├── VectorSearch/ # 向量化 / 向量搜索实现
│ └── DemoConfigureServices.cs # 统一的 DI 服务注册入口
│
└── Models/ # 数据模型层
├── DTOs/ # 通用 DTO
├── LocalDBModels/ # 本地数据库模型
├── OrderDemo/ # 订单演示模型
├── EmbeddingRequest.cs # 嵌入请求
├── SparseEmbeddingResponse.cs # 稀疏向量响应
├── SearchResult.cs # 检索结果
└── OperationResult.cs # 操作结果
