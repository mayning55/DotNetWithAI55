using System;
using Models.LocalDBModels;

namespace Contracts.LocalDBInterfaces;
/// <summary>
/// 生成数据库查询语句
/// </summary>
public interface ISqlGeneratorService
{
    Task<string> GenerateSqlFromNaturalLanguage(string userInput, DatabaseSchema dbschema);
}
