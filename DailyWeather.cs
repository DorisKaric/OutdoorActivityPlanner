// DailyWeather.cs
// Custom class that represents the weather for ONE forecast day.
// Program.cs creates an array of 7 DailyWeather objects (one per day)
// and calls Evaluate() on each one to get a recommendation and a reason.
// No inheritance is used.

using System.Globalization;

namespace OutdoorActivityPlanner
{
    public class DailyWeather
    {
        // ---------- Decision-rule settings ----------
        // How far past the user's limit a value can be and still count as "slightly" over.
        // Anything farther than this is "significantly" over and makes the day Not Recommended.
        private const double TEMP_TOLERANCE = 5.0;   // degrees F
        private const int RAIN_TOLERANCE = 15;       // percentage points
        private const double WIND_TOLERANCE = 5.0;   // mph

        // ---------- Properties (the weather data for this day) ----------
        public string Date { get; set; }               // "2026-12-07" (from the API)
        public double MaxTemp { get; set; }            // high, degrees F
        public double MinTemp { get; set; }            // low, degrees F
        public int PrecipProbability { get; set; }     // max chance of rain, %
        public double MaxWind { get; set; }            // max wind speed, mph

        // ---------- Properties filled in by Evaluate() ----------
        public string Recommendation { get; set; }     // Recommended / Acceptable / Not Recommended
        public string Reason { get; set; }             // explanation shown to the user

        // ---------- Constructor ----------
        public DailyWeather(string date, double maxTemp, double minTemp, int precipProbability, double maxWind)
        {
            Date = date;
            MaxTemp = maxTemp;
            MinTemp = minTemp;
            PrecipProbability = precipProbability;
            MaxWind = maxWind;
            Recommendation = "Not evaluated";
            Reason = "";
        }

        // ---------- Methods ----------

        // Compares this day's weather with the user's preferences, then sets
        // Recommendation and Reason.
        //
        // Decision rules:
        //   Recommended     -> temperature, rain AND wind are all within the preferences.
        //   Not Recommended -> any one condition is SIGNIFICANTLY outside the preferences,
        //                      OR two or more conditions are outside the preferences.
        //   Acceptable      -> exactly one condition is only SLIGHTLY outside the preferences.
        public void Evaluate(double prefMinTemp, double prefMaxTemp, int maxRain, double maxWind)
        {
            // Is each condition within the user's preferences? (uses &&)
            bool tempOK = MinTemp >= prefMinTemp && MaxTemp <= prefMaxTemp;
            bool rainOK = PrecipProbability <= maxRain;
            bool windOK = MaxWind <= maxWind;

            // Is each condition far outside the preferences? (uses ||)
            bool tempFarOff = MinTemp < prefMinTemp - TEMP_TOLERANCE || MaxTemp > prefMaxTemp + TEMP_TOLERANCE;
            bool rainFarOff = PrecipProbability > maxRain + RAIN_TOLERANCE;
            bool windFarOff = MaxWind > maxWind + WIND_TOLERANCE;

            // Count how many conditions are outside the preferences
            int problemCount = 0;
            if (!tempOK) problemCount++;
            if (!rainOK) problemCount++;
            if (!windOK) problemCount++;

            // Pick the category
            if (tempOK && rainOK && windOK)
            {
                Recommendation = "Recommended";
            }
            else if (tempFarOff || rainFarOff || windFarOff || problemCount >= 2)
            {
                Recommendation = "Not Recommended";
            }
            else
            {
                Recommendation = "Acceptable";
            }

            // Build the reason, one problem at a time
            if (problemCount == 0)
            {
                Reason = "all conditions are within your preferences.";
                return;
            }

            Reason = "";

            if (MinTemp < prefMinTemp)
            {
                Reason += AddSeparator() + "low of " + MinTemp.ToString("F0") + "F is "
                        + (MinTemp < prefMinTemp - TEMP_TOLERANCE ? "well" : "slightly")
                        + " below your minimum of " + prefMinTemp.ToString("F0") + "F";
            }
            if (MaxTemp > prefMaxTemp)
            {
                Reason += AddSeparator() + "high of " + MaxTemp.ToString("F0") + "F is "
                        + (MaxTemp > prefMaxTemp + TEMP_TOLERANCE ? "well" : "slightly")
                        + " above your maximum of " + prefMaxTemp.ToString("F0") + "F";
            }
            if (!rainOK)
            {
                Reason += AddSeparator() + "precipitation probability of " + PrecipProbability + "% "
                        + (rainFarOff ? "significantly" : "slightly")
                        + " exceeds your limit of " + maxRain + "%";
            }
            if (!windOK)
            {
                Reason += AddSeparator() + "wind speed of " + MaxWind.ToString("F0") + " mph "
                        + (windFarOff ? "significantly" : "slightly")
                        + " exceeds your limit of " + maxWind.ToString("F0") + " mph";
            }

            Reason += ".";
        }

        // Returns "" for the first problem and "; " for the ones after it.
        private string AddSeparator()
        {
            if (Reason == "")
            {
                return "";
            }
            return "; ";
        }

        // Turns "2026-12-07" into "Mon Dec 7" for display.
        public string GetDisplayDate()
        {
            DateTime parsed;
            bool ok = DateTime.TryParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                             DateTimeStyles.None, out parsed);
            if (ok)
            {
                return parsed.ToString("ddd MMM d", CultureInfo.InvariantCulture);
            }
            return Date; // if the date is in an unexpected format, show it as-is
        }

        // Returns one row of the report table, lined up in columns.
        public string ToTableRow()
        {
            string highLow = MaxTemp.ToString("F0") + " / " + MinTemp.ToString("F0");
            return GetDisplayDate().PadRight(13)
                 + highLow.PadRight(15)
                 + PrecipProbability.ToString().PadRight(10)
                 + MaxWind.ToString("F0").PadRight(12)
                 + Recommendation;
        }
    }
}
