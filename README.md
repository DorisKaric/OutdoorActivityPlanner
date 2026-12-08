# Smart Outdoor Activity Planner

A C# console application that retrieves a 7-day weather forecast from the
[Open-Meteo](https://open-meteo.com/) API and recommends which days are suitable
for an outdoor activity, based on the user's temperature, precipitation and wind preferences.

## Features
- Predefined locations: Norman OK, Oklahoma City OK, Dallas TX, Denver CO
- Retrieves a 7-day forecast as JSON and deserializes it with `JsonSerializer.Deserialize<WeatherResponse>(json)`
- Stores the forecast in arrays and in an array of `DailyWeather` objects
- Classifies each day as **Recommended**, **Acceptable**, or **Not Recommended**, with a reason
- Summarizes how many days fall in each category
- Optionally saves the report to `WeatherReport.txt`

## Files
| File | Purpose |
|------|---------|
| `Program.cs` | Main program: user input, API request, evaluation loop, report, file writing |
| `DailyWeather.cs` | Custom class for one forecast day, with the decision rules in `Evaluate()` |
| `WeatherResponse.cs` | Classes that match the Open-Meteo JSON structure |

## Decision rules
- **Recommended:** the temperature, rain chance and wind are all within the user's preferences.
- **Acceptable:** exactly one condition is slightly outside the preferences
  (temperature within 5°F, rain within 15 percentage points, wind within 5 mph).
- **Not Recommended:** any condition is beyond those tolerances, or two or more conditions are outside the preferences.

## How to run
Requires the .NET 8 SDK (or Visual Studio 2022).

```
dotnet run
```

## Data source
Weather data provided by [Open-Meteo](https://open-meteo.com/) (free for non-commercial use).
