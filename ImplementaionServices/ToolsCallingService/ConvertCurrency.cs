using System;
using System.ComponentModel;

namespace ImplementaionServices.ToolsCallingService;


public class ConvertCurrency
{
    [Description("将金额从一种货币转换为另一种货币")]
    public string GetConvertCurrency(double amount, string fromCurrency, string toCurrency)
    {
        // 模拟汇率
        var rates = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
            {
                { "CNY", 1.0 },
                { "USD", 0.14 },
                { "EUR", 0.13 },
                { "JPY", 21.5 }
            };

        if (!rates.TryGetValue(fromCurrency, out var fromRate) ||
            !rates.TryGetValue(toCurrency, out var toRate))
        {
            return $"错误: 不支持的货币代码 ({fromCurrency} 或 {toCurrency})";
        }

        var amountInBase = amount / fromRate;
        var result = amountInBase * toRate;

        return $"{amount} {fromCurrency} 约等于 {result:F2} {toCurrency} (模拟汇率)";
    }

}
