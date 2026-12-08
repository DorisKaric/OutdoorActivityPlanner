// Program.cs
// Smart Outdoor Activity Planner
// Gets a 7-day forecast from the Open-Meteo API, compares each day with the
// user's preferences, and recommends which days are good for an outdoor activity.
// Weather data provider: Open-Meteo (https://open-meteo.com/)

using System.Text.Json;

namespace OutdoorActivityPlanner
{
    internal class Program
    {
        // One HttpClient is reused for every request.
        static readonly HttpClient client = new HttpClient();

        // ---------- Predefined locations (parallel arrays) ----------
        // Index 0 = Norman, index 1 = Oklahoma City, and so on.
        static string[] locationNames = { "Norman, Oklahoma", "Oklahoma City, Oklahoma", "Dallas, Texas", "Denver, Colorado" };
        static double[] latitudes = { 35.22, 35.47, 32.78, 39.74 };
        static double[] longitudes = { -97.44, -97.52, -96.80, -104.99 };

        const string REPORT_FILE = "WeatherReport.txt";

        static async Task Main(string[] args)
        {
            Console.WriteLine("==============================================");
            Console.WriteLine("       SMART OUTDOOR ACTIVITY PLANNER");
            Console.WriteLine("==============================================");

            bool keepGoing = true;

            while (keepGoing)
            {
                // ===== STEP 1: User input =====
                int locationIndex = AskForLocation();
                if (locationIndex == -1)
                {
                    break; // user chose to exit
                }

                Console.Write("\nEnter your outdoor activity: ");
                string activity = Console.ReadLine();
                if (activity == null || activity.Trim() == "")
                {
                    activity = "Outdoor activity";
                }
                activity = activity.Trim();

                double prefMinTemp;
                double prefMaxTemp;
                AskForTemperatureRange(out prefMinTemp, out prefMaxTemp);

                int maxRain = AskForRainLimit();
                double maxWind = AskForWindLimit();

                // ===== STEP 2: Retrieve the forecast from the API =====
                Console.WriteLine("\nRetrieving weather forecast...");
                WeatherResponse report = await GetForecast(latitudes[locationIndex], longitudes[locationIndex]);

                // Make sure we actually got usable data before using it
                if (!IsValidForecast(report))
                {
                    Console.WriteLine("Sorry, the weather forecast could not be retrieved or was incomplete.");
                    Console.WriteLine("Please check your internet connection and try again.");
                    keepGoing = AskYesNo("\nWould you like to try again? (Y/N): ");
                    continue;
                }

                // ===== STEP 3: Copy the JSON data into arrays =====
                string[] dates = report.daily.time;
                double[] maxTemps = report.daily.temperature_2m_max;
                double[] minTemps = report.daily.temperature_2m_min;
                int[] precipProbs = report.daily.precipitation_probability_max;
                double[] maxWinds = report.daily.wind_speed_10m_max;

                // ===== STEP 4: Build an array of DailyWeather objects and evaluate each day =====
                Console.WriteLine("Evaluating your preferences...");

                DailyWeather[] forecast = new DailyWeather[dates.Length];
                int recommendedCount = 0;
                int acceptableCount = 0;
                int notRecommendedCount = 0;

                for (int i = 0; i < dates.Length; i++)
                {
                    // The same index i links each date with its weather values
                    forecast[i] = new DailyWeather(dates[i], maxTemps[i], minTemps[i], precipProbs[i], maxWinds[i]);
                    forecast[i].Evaluate(prefMinTemp, prefMaxTemp, maxRain, maxWind);

                    // Simple counters for the summary
                    if (forecast[i].Recommendation == "Recommended")
                    {
                        recommendedCount++;
                    }
                    else if (forecast[i].Recommendation == "Acceptable")
                    {
                        acceptableCount++;
                    }
                    else
                    {
                        notRecommendedCount++;
                    }
                }

                // ===== STEP 5: Display the results =====
                // The same text is shown on screen and (optionally) saved to the file.
                string reportText = BuildReport(locationNames[locationIndex], activity,
                                                prefMinTemp, prefMaxTemp, maxRain, maxWind,
                                                forecast, recommendedCount, acceptableCount, notRecommendedCount);
                Console.WriteLine();
                Console.WriteLine(reportText);

                // ===== STEP 6: Optionally write the results to a file =====
                if (AskYesNo("Would you like to save this report? (Y/N): "))
                {
                    File.WriteAllText(REPORT_FILE, reportText);
                    Console.WriteLine("Report saved to " + Path.GetFullPath(REPORT_FILE));
                }

                // ===== STEP 7: Run again or exit =====
                keepGoing = AskYesNo("\nWould you like to evaluate another activity? (Y/N): ");
                Console.WriteLine();
            }

            Console.WriteLine("Thank you for using the Outdoor Activity Planner.");
            Console.WriteLine("Weather data provider: Open-Meteo (https://open-meteo.com/)");
        }

        // ------------------------------------------------------------------
        // API
        // ------------------------------------------------------------------

        // Requests the 7-day forecast and deserializes the JSON into a WeatherResponse.
        // Returns null if the request fails (for example, no internet connection).
        static async Task<WeatherResponse> GetForecast(double latitude, double longitude)
        {
            string url = "https://api.open-meteo.com/v1/forecast"
                       + "?latitude=" + latitude.ToString(System.Globalization.CultureInfo.InvariantCulture)
                       + "&longitude=" + longitude.ToString(System.Globalization.CultureInfo.InvariantCulture)
                       + "&daily=temperature_2m_max,temperature_2m_min,precipitation_probability_max,wind_speed_10m_max"
                       + "&temperature_unit=fahrenheit&wind_speed_unit=mph"
                       + "&timezone=auto&forecast_days=7";

            try
            {
                string json = await client.GetStringAsync(url);
                WeatherResponse report = JsonSerializer.Deserialize<WeatherResponse>(json);
                return report;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error contacting the weather service: " + ex.Message);
                return null;
            }
        }

        // Checks that the response has all five arrays and that they are the same length,
        // so that index i means the same day in every array.
        static bool IsValidForecast(WeatherResponse report)
        {
            if (report == null || report.daily == null)
            {
                return false;
            }

            Daily d = report.daily;
            if (d.time == null || d.temperature_2m_max == null || d.temperature_2m_min == null
                || d.precipitation_probability_max == null || d.wind_speed_10m_max == null)
            {
                return false;
            }

            int days = d.time.Length;
            if (days == 0
                || d.temperature_2m_max.Length != days || d.temperature_2m_min.Length != days
                || d.precipitation_probability_max.Length != days || d.wind_speed_10m_max.Length != days)
            {
                return false;
            }

            return true;
        }

        // ------------------------------------------------------------------
        // User input (basic if/else range checks with a chance to try again)
        // ------------------------------------------------------------------

        // Returns the array index of the chosen location, or -1 if the user wants to exit.
        static int AskForLocation()
        {
            while (true)
            {
                Console.WriteLine("\nSelect a location:");
                for (int i = 0; i < locationNames.Length; i++)
                {
                    Console.WriteLine((i + 1) + ". " + locationNames[i]);
                }
                Console.WriteLine("0. Exit");
                Console.Write("Enter your choice: ");
                int choice = Convert.ToInt32(Console.ReadLine());

                if (choice == 0)
                {
                    return -1;
                }
                else if (choice >= 1 && choice <= locationNames.Length)
                {
                    return choice - 1; // menu starts at 1, arrays start at 0
                }
                else
                {
                    Console.WriteLine("Invalid choice. Please enter a number from 0 to " + locationNames.Length + ".");
                }
            }
        }

        static void AskForTemperatureRange(out double minTemp, out double maxTemp)
        {
            while (true)
            {
                Console.Write("\nPreferred minimum temperature (F): ");
                minTemp = Convert.ToDouble(Console.ReadLine());
                Console.Write("Preferred maximum temperature (F): ");
                maxTemp = Convert.ToDouble(Console.ReadLine());

                if (minTemp < -50 || minTemp > 130 || maxTemp < -50 || maxTemp > 130)
                {
                    Console.WriteLine("Temperatures must be between -50F and 130F. Please try again.");
                }
                else if (minTemp >= maxTemp)
                {
                    Console.WriteLine("The minimum temperature must be lower than the maximum temperature. Please try again.");
                }
                else
                {
                    return;
                }
            }
        }

        static int AskForRainLimit()
        {
            while (true)
            {
                Console.Write("Maximum precipitation probability (%): ");
                int rain = Convert.ToInt32(Console.ReadLine());

                if (rain >= 0 && rain <= 100)
                {
                    return rain;
                }
                Console.WriteLine("Precipitation probability must be between 0 and 100. Please try again.");
            }
        }

        static double AskForWindLimit()
        {
            while (true)
            {
                Console.Write("Maximum wind speed (mph): ");
                double wind = Convert.ToDouble(Console.ReadLine());

                if (wind >= 0 && wind <= 100)
                {
                    return wind;
                }
                Console.WriteLine("Wind speed must be between 0 and 100 mph. Please try again.");
            }
        }

        // Keeps asking until the user types Y or N. Returns true for Y.
        static bool AskYesNo(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string answer = Console.ReadLine();
                if (answer != null)
                {
                    answer = answer.Trim().ToUpper();
                }

                if (answer == "Y" || answer == "YES")
                {
                    return true;
                }
                else if (answer == "N" || answer == "NO")
                {
                    return false;
                }
                Console.WriteLine("Please enter Y or N.");
            }
        }

        // ------------------------------------------------------------------
        // Report
        // ------------------------------------------------------------------

        // Builds the full report as one string, used for both the console and the file.
        static string BuildReport(string location, string activity,
                                  double prefMinTemp, double prefMaxTemp, int maxRain, double maxWind,
                                  DailyWeather[] forecast,
                                  int recommendedCount, int acceptableCount, int notRecommendedCount)
        {
            string nl = Environment.NewLine;
            string divider = "-----------------------------------------------------------------";
            string r = "";

            r += "SMART OUTDOOR ACTIVITY PLANNER - RECOMMENDATION REPORT" + nl;
            r += "Generated: " + DateTime.Now.ToString("yyyy-MM-dd h:mm tt") + nl + nl;

            r += "Location: " + location + nl;
            r += "Activity: " + activity + nl + nl;

            r += "Your Preferences" + nl;
            r += "  Temperature range:          " + prefMinTemp + "F to " + prefMaxTemp + "F" + nl;
            r += "  Max precipitation chance:   " + maxRain + "%" + nl;
            r += "  Max wind speed:             " + maxWind + " mph" + nl + nl;

            r += "7-Day Forecast" + nl;
            r += divider + nl;
            r += "Date".PadRight(13) + "High / Low (F)".PadRight(15) + "Rain (%)".PadRight(10)
               + "Wind (mph)".PadRight(12) + "Result" + nl;
            r += divider + nl;
            for (int i = 0; i < forecast.Length; i++)
            {
                r += forecast[i].ToTableRow() + nl;
            }
            r += divider + nl + nl;

            r += "Recommendation Summary" + nl;
            r += "  Recommended:      " + recommendedCount + " day(s)" + nl;
            r += "  Acceptable:       " + acceptableCount + " day(s)" + nl;
            r += "  Not Recommended:  " + notRecommendedCount + " day(s)" + nl + nl;

            r += "Reasons" + nl;
            for (int i = 0; i < forecast.Length; i++)
            {
                r += "  " + forecast[i].GetDisplayDate() + ": " + forecast[i].Recommendation
                   + " - " + forecast[i].Reason + nl;
            }
            r += nl;

            r += "Weather data provider: Open-Meteo (https://open-meteo.com/)" + nl;
            return r;
        }
    }
}
