// WeatherResponse.cs
// These classes match the shape of the JSON that Open-Meteo returns, so that
// JsonSerializer.Deserialize<WeatherResponse>(json) can fill them in automatically.
// The property names are lowercase on purpose: they must match the JSON keys exactly.

namespace OutdoorActivityPlanner
{
    // The top level of the JSON response: { "daily": { ... } }
    public class WeatherResponse
    {
        public double latitude { get; set; }
        public double longitude { get; set; }
        public string timezone { get; set; }
        public Daily daily { get; set; }
    }

    // The "daily" part of the JSON. Each property is an array with one value per day.
    // Index 0 is the first day, index 1 is the second day, and so on.
    public class Daily
    {
        public string[] time { get; set; }
        public double[] temperature_2m_max { get; set; }
        public double[] temperature_2m_min { get; set; }
        public int[] precipitation_probability_max { get; set; }
        public double[] wind_speed_10m_max { get; set; }
    }
}
