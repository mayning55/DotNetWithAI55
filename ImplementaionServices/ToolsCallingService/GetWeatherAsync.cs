using System;
using System.ComponentModel;

namespace ImplementaionServices.ToolsCallingService;

public class GetWeatherAsync
{
    /// <summary>
    /// 特性描档说明让AI了解这个方法是用来做什么的。
    /// </summary>
    /// <param name="city"></param>
    /// <returns>返回当前天气和未来一周的天气预测情况</returns>
    [Description("获取指定城市的当前天气状况")]
    public async Task<string> GetWeather(string city)
    {
        CoordinatesAsync coordinates = new CoordinatesAsync();
        var (lat, lon) = await coordinates.GetCoordinatesAsync(city);
        var weatherData = await coordinates.GetWeatherAsync(lat, lon);
        string comingWeek = "";
        for (int i = 0; i < weatherData.Daily.Time.Count; i++)
        {
            comingWeek += $"{weatherData.Daily.Time[i]:yyyy-MM-dd} | " +
            $"天气:{coordinates.GetWeatherDescription(weatherData.Daily.WeatherCode[i])}" +
                $"最高: {weatherData.Daily.TemperatureMax[i]}°C | " +
                $"最低: {weatherData.Daily.TemperatureMin[i]}°C";
        }
        return $"""
        {city}当前天气: {coordinates.GetWeatherDescription(weatherData.Current.WeatherCode)},
        {coordinates.IsDayDescription(weatherData.Current.IsDay)}温度: {weatherData.Current.Temperature},
        风速: {weatherData.Current.WindSpeed} km/h",
        {comingWeek}
        """;
    }

}
