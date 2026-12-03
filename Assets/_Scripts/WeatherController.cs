using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Resolves a configured city through Open-Meteo and displays its current
/// outdoor conditions on the factory overview panel.
/// </summary>
public class WeatherController : MonoBehaviour
{
    [SerializeField] private TMP_Text weatherCondition;

    [SerializeField, Tooltip("Enter a city, optionally followed by a country.")]
    private string city = "Vadodara, India";

    // Cache the geocoding result so periodic updates can use the forecast endpoint directly.
    private LocationResult location;

    // Store the formatted text from the most recent successful weather request.
    private string lastReading;

    private IEnumerator Start()
    {
        if (weatherCondition == null)
        {
            Debug.LogError("Assign Weather Condition in the Inspector.", this);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            weatherCondition.text = "Enter a city in the Weather Controller.";
            yield break;
        }

        // Geocoding converts the designer-entered city into latitude and longitude.
        // Wait for the lookup to complete before starting any forecast requests.
        weatherCondition.text = $"Finding {city.Trim()}…";
        yield return FindCity(city.Trim());

        // A failed lookup or an unmatched city leaves us without coordinates to query.
        if (location == null)
            yield break;

        // Fetch immediately, then wait 15 minutes after each request completes.
        // Realtime waits let the refresh interval run independently of Time.timeScale.
        while (true)
        {
            yield return FetchWeather();
            yield return new WaitForSecondsRealtime(15 * 60);
        }
    }

    private IEnumerator FindCity(string cityName)
    {
        // Escape spaces and punctuation so input such as "Vadodara, India"
        // can be passed as a single URL query parameter.
        string query = UnityWebRequest.EscapeURL(cityName);
        string url = $"https://geocoding-api.open-meteo.com/v1/search?name={query}&count=1&language=en";

        using var request = UnityWebRequest.Get(url);
        request.timeout = 10;

        // Yielding the request lets Unity continue rendering while the HTTP call runs.
        yield return request.SendWebRequest();

        GeocodingResponse response = ReadResponse<GeocodingResponse>(request);

        if (response == null)
            yield break;

        // A successful HTTP response can still contain no matching locations.
        if (response.results == null || response.results.Length == 0)
        {
            weatherCondition.text = $"City not found · {cityName}";
            yield break;
        }

        // The query asks for one result. Use its returned name in the dashboard heading.
        location = response.results[0];
        weatherCondition.text = $"Loading weather for {location.name}…";
    }

    private IEnumerator FetchWeather()
    {
        const string fields = "temperature_2m,relative_humidity_2m,weather_code";

        // Format the coordinates with decimal points even on devices whose
        // regional settings use commas as decimal separators.
        string url = FormattableString.Invariant(
            $"https://api.open-meteo.com/v1/forecast?latitude={location.latitude}&longitude={location.longitude}&current={fields}"
        );

        using var request = UnityWebRequest.Get(url);
        request.timeout = 10;
        yield return request.SendWebRequest();

        WeatherResponse response = ReadResponse<WeatherResponse>(request);

        if (response == null)
            yield break;

        CurrentWeather current = response.current;

        // Require a timestamped current-weather record before replacing the cached reading.
        if (current == null || string.IsNullOrEmpty(current.time))
        {
            ShowUnavailable("The response did not contain current weather.");
            yield break;
        }

        lastReading =
            $"Outdoor weather · {location.name}\n" +
            $"{current.temperature_2m:0.#} °C · {current.relative_humidity_2m}% humidity\n" +
            $"{GetCondition(current.weather_code)} · Open-Meteo";

        weatherCondition.text = lastReading;
    }

    /// <summary>
    /// Reads either endpoint's response into its expected JSON structure.
    /// Returns null after reporting a request or parsing failure.
    /// </summary>
    private T ReadResponse<T>(UnityWebRequest request) where T : class
    {
        if (request.result != UnityWebRequest.Result.Success)
        {
            ShowUnavailable(request.error);
            return null;
        }

        try
        {
            T response = JsonUtility.FromJson<T>(request.downloadHandler.text);

            if (response == null)
                ShowUnavailable("The server returned an empty response.");

            return response;
        }
        catch (ArgumentException exception)
        {
            ShowUnavailable(exception.Message);
            return null;
        }
    }

    private void ShowUnavailable(string reason)
    {
        // Keep the technical error in the Console and show a readable status in the UI.
        Debug.LogWarning($"Weather Controller: {reason}", this);

        // If a refresh fails after a successful request, keep the previous
        // reading visible and label it so it isn't mistaken for a fresh result.
        weatherCondition.text = string.IsNullOrEmpty(lastReading)
            ? "Outdoor weather unavailable"
            : $"{lastReading}\nLast available reading";
    }

    private static string GetCondition(int code)
    {
        // Group Open-Meteo's WMO weather codes into short dashboard labels.
        return code switch
        {
            0 => "Clear sky",
            1 => "Mainly clear",
            2 => "Partly cloudy",
            3 => "Overcast",
            45 or 48 => "Fog",
            51 or 53 or 55 => "Drizzle",
            56 or 57 => "Freezing drizzle",
            61 or 63 or 65 => "Rain",
            66 or 67 => "Freezing rain",
            71 or 73 or 75 or 77 => "Snow",
            80 or 81 or 82 => "Rain showers",
            85 or 86 => "Snow showers",
            95 or 96 or 99 => "Thunderstorm",
            _ => "Unknown condition"
        };
    }

    // These fields match the Open-Meteo JSON keys used by JsonUtility.
    // Each class declares only the response fields this controller reads.
    [Serializable]
    private class GeocodingResponse
    {
        public LocationResult[] results;
    }

    [Serializable]
    private class LocationResult
    {
        public string name;
        public float latitude;
        public float longitude;
    }

    [Serializable]
    private class WeatherResponse
    {
        public CurrentWeather current;
    }

    [Serializable]
    private class CurrentWeather
    {
        public string time;
        public float temperature_2m;
        public int relative_humidity_2m;
        public int weather_code;
    }
}