using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImplementaionServices.ToolsCallingService;
/// <summary>
/// 从网络OpenMeteoWeather查询地区的天气情况
/// </summary>
public class CoordinatesAsync
{
    private readonly HttpClient client = new HttpClient();
    /// <summary>
    /// 获取城市的纬度和经度
    /// </summary>
    /// <param name="cityName">城市名称</param>
    /// <returns>纬度latitude（-90 到 90 度）和经度longitude（-180 到 180 ）</returns>
    /// <exception cref="Exception"></exception>
    public async Task<(double Lat, double Lon)> GetCoordinatesAsync(string cityName)
    {
        string url = $"https://geocoding-api.open-meteo.com/v1/search?name={cityName}&count=1&language=zh&format=json";

        var json = await client.GetStringAsync(url);
        var data = JsonSerializer.Deserialize<GeoResponse>(json);
        // 返回搜索到的第一个结果
        if (data?.Results != null && data.Results.Count > 0)
        {
            return (data.Results[0].Latitude, data.Results[0].Longitude);
        }

        throw new Exception("未找到该城市。请检查城市名称，或补充完整的市。");
    }
    /// <summary>
    /// 根据城市的纬度和经度获取天气情况
    /// https://open-meteo.com/en/docs?latitude=23.12&longitude=113.26&hourly=temperature_2m,wind_speed_10m,weather_code
    /// </summary>
    /// <param name="lat"></param>
    /// <param name="lon"></param>
    /// <returns></returns>
    public async Task<WeatherResponse> GetWeatherAsync(double lat, double lon)
    {

        string url = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
                      $"&current=is_day,temperature_2m,wind_speed_10m,weather_code" +
                      $"&daily=temperature_2m_max,temperature_2m_min,weather_code" +
                      $"&timezone=Asia%2FShanghai";

        var json = await client.GetStringAsync(url);
        return JsonSerializer.Deserialize<WeatherResponse>(json);
    }
    public class GeoResponse
    {
        [JsonPropertyName("results")]
        public List<GeoResult> Results { get; set; }
    }
    /// <summary>
    /// 城市的相关部分信息
    /// </summary>
    public class GeoResult
    {
        [JsonPropertyName("latitude")]
        public double Latitude { get; set; }

        [JsonPropertyName("longitude")]
        public double Longitude { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }
        [JsonPropertyName("country")]
        public string country { get; set; }
        [JsonPropertyName("admin1")]
        public string admin1 { get; set; }
    }
    /// <summary>
    /// 当前天气情况和未来7天的天气预测情况
    /// </summary>
    public class WeatherResponse
    {
        [JsonPropertyName("current")]
        public CurrentWeather Current { get; set; }

        [JsonPropertyName("daily")]
        public DailyWeather Daily { get; set; }
    }

    public class CurrentWeather
    {
        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("wind_speed_10m")]
        public double WindSpeed { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }
        [JsonPropertyName("is_day")]
        public int IsDay { get; set; }
    }

    public class DailyWeather
    {
        [JsonPropertyName("time")]
        public List<DateTime> Time { get; set; }

        [JsonPropertyName("temperature_2m_max")]
        public List<double> TemperatureMax { get; set; }

        [JsonPropertyName("temperature_2m_min")]
        public List<double> TemperatureMin { get; set; }

        [JsonPropertyName("weather_code")]
        public List<int> WeatherCode { get; set; }
    }
    public string IsDayDescription(int code)
    {
        return code == 0 ? "夜晚" : "白天";
    }
    public string GetWeatherDescription(int code)
    {
        return code switch
        {
            0 => "晴朗",
            1 => "大部晴朗",
            2 => "多云",
            3 => "阴天",
            45 => "有雾",
            48 => "雾凇",
            51 => "毛毛雨 (轻)",
            53 => "毛毛雨 (中)",
            55 => "毛毛雨 (强)",
            61 => "小雨",
            63 => "中雨",
            65 => "大雨",
            80 => "阵雨 (轻)",
            95 => "雷雨",
            _ => "未知"
        };
    }

}
