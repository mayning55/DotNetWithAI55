using Contracts.ApplicationInterfaces;
using Microsoft.AspNetCore.Mvc;
using Models;
using Models.DTOs;

namespace WebAppAPIDemo.Controllers;


[Route("api/[controller]")]
[ApiController]
public class ValueTestController : ControllerBase
{
    private readonly IVectorSearchService vectorService;
    const string collectionName = "testcollection";

    public ValueTestController(IVectorSearchService vectorService)
    {
        this.vectorService = vectorService;
    }
    /// <summary>
    /// 增加测试用
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    [HttpPut("AddText")]
    public async Task<IActionResult> AddTextAPIAsync(List<string> texts)
    {
        if (texts == null || texts.Count == 0)
        {
            return BadRequest("不能为空。");
        }
        var result = await vectorService.AddTextsAsync(collectionName, texts);

        if (result.Success)
        {
            return Ok(result);
        }

        else
        {
            return BadRequest(result.Message);
        }

    }

    /// <summary>
    /// 根据查询文本在向量数据库中查找最相似的文本。
    /// </summary>
    /// <param name="queryText">查询文本。</param>
    /// <param name="limit">返回结果的最大数量（可选，默认为3）。</param>
    /// <returns>包含相似文本及其分数的列表。</returns>
    [HttpGet("Hybridquery")]
    public async Task<IActionResult> HybridQueryTextAPIAsync([FromBody] DTOinput queryText, int? limit)
    {
        int actualLimit = limit ?? 3;
        return await HandleRequestAsync(() => vectorService.HybridQueryAsync(collectionName, queryText.InputText, actualLimit));
    }
    [HttpGet("DesceQuery")]
    public async Task<IActionResult> DesceQueryTextAPIAsync([FromBody] DTOinput queryText, int? limit)
    {
        int actualLimit = limit ?? 3;
        return await HandleRequestAsync(() => vectorService.DenseQueryAsync(collectionName, queryText.InputText, actualLimit));
    }
    [HttpGet("SparseQuery")]
    public async Task<IActionResult> SparseQueryTextAPIAsync([FromBody] DTOinput queryText, int? limit)
    {
        int actualLimit = limit ?? 3;
        return await HandleRequestAsync(() => vectorService.SparseQueryAsync(collectionName, queryText.InputText, actualLimit));
    }

    private async Task<IActionResult> HandleRequestAsync(Func<Task<List<SearchResult>>> queryAction)
    {
        try
        {
            var result = await queryAction();
            return Ok(result);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(503, $"向量检索服务不可用: {ex.Message}");
        }
        catch (Exception)
        {
            return StatusCode(500, "服务器内部错误");
        }
    }
}

