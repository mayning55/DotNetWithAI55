using Contracts.LocalDBInterfaces;
using ImplementaionServices.LocalDBTools;
using Microsoft.AspNetCore.Mvc;
using Models.DTOs;
using Models.LocalDBModels;

namespace WebAppAPIDemo.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LocalDataController : ControllerBase
    {
        private readonly ILogger<LocalDataController> logger;
        private readonly ISqlGeneratorService sqlGeneratorService;
        private readonly DBSchemaExtractor dBSchemaExtractor;
        private readonly ExecuteQuery executeQuery;
        public LocalDataController(ILogger<LocalDataController> logger, ISqlGeneratorService sqlGeneratorService, DBSchemaExtractor dBSchemaExtractor, ExecuteQuery executeQuery)
        {
            this.logger = logger;
            this.sqlGeneratorService = sqlGeneratorService;
            this.dBSchemaExtractor = dBSchemaExtractor;
            this.executeQuery = executeQuery;

        }

        [HttpPost("localdatasearch")]
        public async Task<IActionResult> SearchAsync([FromBody] DTOinput text)
        {
            if (text == null || string.IsNullOrWhiteSpace(text.InputText))
            {
                return BadRequest("请提供有效的输入文本;");
            }
            DatabaseSchema dbSchemasInfo;
            string generatedSql;
            try
            {
                dbSchemasInfo = dBSchemaExtractor.GetDatabaseSchema();
                generatedSql = await sqlGeneratorService.GenerateSqlFromNaturalLanguage(text.InputText, dbSchemasInfo);
                logger.LogInformation($"生成的 SQL: {generatedSql}");
            }
            catch (Exception ex)
            {
                logger.LogInformation($"发生错误: {ex.Message}");
                return BadRequest($"生成 SQL 失败: {ex.Message}");
            }
            if (string.IsNullOrWhiteSpace(generatedSql))
            {
                return BadRequest("未能生成有效的 SQL 语句。");
            }

            DatabaseQueryResult databaseQueryResult;
            try
            {
                databaseQueryResult = await executeQuery.ExecuteQueryAsync(generatedSql);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "执行查询过程中发生错误。SQL: {Sql}", generatedSql);
                return StatusCode(500, $"执行查询失败: {ex.Message}");
            }
            return Ok(new
            {
                Sql = generatedSql,
                Data = databaseQueryResult,
                Message = "执行成功"
            });
        }
    }
}
