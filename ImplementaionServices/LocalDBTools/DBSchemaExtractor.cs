using System;
using Microsoft.EntityFrameworkCore;
using Models.LocalDBModels;

namespace ImplementaionServices.LocalDBTools;
/// <summary>
/// 提取数据库结构
/// Leetcode3564. 季节性销售分析
/// Scaffold反向生成
/// </summary>
public class DBSchemaExtractor
{
    private readonly LcContext dbContext;
    public DBSchemaExtractor(LcContext dbContext)
    {
        this.dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public DatabaseSchema GetDatabaseSchema()
    {
        var schema = new DatabaseSchema();
        var model = dbContext.Model;

        // 获取所有实体类型（即数据库中的表）
        foreach (var entityType in model.GetEntityTypes())
        {
            var table = new TableInfo
            {
                // 获取表名和Schema
                Schema = entityType.GetSchema() ?? "dbo",
                Name = entityType.GetTableName()
            };

            // 获取所有属性（即数据库中的列）
            foreach (var property in entityType.GetProperties())
            {
                if (property.IsShadowProperty()) continue;

                table.Columns.Add(new ColumnInfo
                {
                    Name = property.GetColumnName(),
                    DataType = property.GetColumnType(),
                    IsNullable = property.IsNullable
                });
            }
            // 外键关系
            foreach (var fk in entityType.GetForeignKeys())
            {
                var principalEntityType = fk.PrincipalEntityType;
                var dependentProperty = fk.Properties.First();

                table.ForeignKeys.Add(new ForeignKeyInfo
                {
                    Name = fk.GetConstraintName(),
                    ColumnName = dependentProperty.GetColumnName(),
                    ReferencedTable = principalEntityType.GetTableName(),
                    ReferencedColumn = fk.PrincipalKey.Properties.First().GetColumnName()
                });
            }

            schema.Tables.Add(table);
        }

        return schema;
    }
}
