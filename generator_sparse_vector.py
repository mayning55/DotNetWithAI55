import numpy as np
from fastapi import FastAPI, HTTPException
from pydantic import BaseModel
from typing import Dict, Union, List
from FlagEmbedding import BGEM3FlagModel

# 初始化 FastAPI 应用
app = FastAPI(title="BGE-M3 嵌入服务")

# 全局加载模型
print("正在加载 BGE-M3 模型，请稍候...")
model = BGEM3FlagModel('BAAI/bge-m3', use_fp16=True)
print("模型加载完成！")

# 定义请求体数据结构
class TextRequest(BaseModel):
    text: str

# 定义响应体数据结构
class SparseVectorResponse(BaseModel):
     # 定义 indices 为整数列表
    indices: List[int]
    # 定义 values 为浮点数列表
    values: List[float]

@app.post("/embeddings/sparse", response_model=SparseVectorResponse)
async def create_sparse_embedding(request: TextRequest):
    """
    接收单个字符串，返回对应的 BGE-M3 稀疏向量。
    """
    try:
        # 模型推理 BGE-M3sparse_vector
        output = model.encode(
            [request.text], 
            batch_size=12, 
            max_length=8192, 
            return_dense=False,   
            return_sparse=True,   
            return_colbert_vecs=False
        )

        # 提取稀疏向量 (lexical_weights)
        sparse_weights = output['lexical_weights'][0]
        # 将字典拆分为两个列表：indices 列表 和 values 列表
        indices = list(sparse_weights.keys())
        values = list(sparse_weights.values())
        


        return {"indices": indices,"values": values}

    except Exception as e:
        # 捕获异常并返回 HTTP 500 错误
        raise HTTPException(status_code=500, detail=str(e))

if __name__ == "__main__":
    import uvicorn
    # 启动服务: host="0.0.0.0" 
    uvicorn.run(
        app, 
        host="0.0.0.0", 
        port=8000,
        log_level="debug"
    )
