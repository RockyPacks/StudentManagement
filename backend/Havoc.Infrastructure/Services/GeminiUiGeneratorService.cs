using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Havoc.Application.Common.Interfaces;
using Havoc.Application.Common.Models;

namespace Havoc.Infrastructure.Services;

public class GeminiUiGeneratorService : IUiGeneratorService
{
    private readonly HttpClient _httpClient;
    private readonly string? _apiKey;

    public GeminiUiGeneratorService(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _apiKey = configuration["Gemini:ApiKey"];
    }

    public async Task<UiTheme> GenerateThemeAsync(string profession)
    {
        // If no API key configured, return a sensible default
        if (string.IsNullOrWhiteSpace(_apiKey) || _apiKey == "REPLACE_WITH_ENV_OR_USER_SECRETS")
            return BuildFallbackTheme(profession, "Gemini API key not configured.");

        var prompt = $@"
You are a UI designer for a training management system.
Generate a JSON configuration for a portal tailored to the profession: '{profession}'.
The JSON must follow this structure exactly:
{{
  ""profession"": ""{profession}"",
  ""primaryColor"": ""#hexcode"",
  ""secondaryColor"": ""#hexcode"",
  ""dashboardWidgets"": [""Widget1"", ""Widget2""],
  ""terminology"": {{ ""Student"": ""Learner"", ""Class"": ""Session"" }},
  ""welcomeMessage"": ""Welcome to your {profession} portal!""
}}
Start your response with '{{' and end with '}}'. Do not include markdown code blocks.
";

        var requestBody = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            }
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={_apiKey}",
                requestBody);

            // Handle rate limiting gracefully — return fallback, don't crash
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                return BuildFallbackTheme(profession, "AI theme generation rate limit reached. Default theme applied.");

            // Handle any other non-success response
            if (!response.IsSuccessStatusCode)
                return BuildFallbackTheme(profession, $"Gemini API error: {(int)response.StatusCode}");

            var result = await response.Content.ReadFromJsonAsync<GeminiResponse>();
            var jsonText = result?.Candidates?[0]?.Content?.Parts?[0]?.Text;

            if (string.IsNullOrEmpty(jsonText))
                return BuildFallbackTheme(profession, "AI returned an empty response.");

            // Strip markdown fences if Gemini adds them despite instructions
            jsonText = jsonText.Trim()
                .Replace("```json", "")
                .Replace("```", "")
                .Trim();

            return JsonSerializer.Deserialize<UiTheme>(
                       jsonText,
                       new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                   ?? BuildFallbackTheme(profession, "Could not parse AI theme.");
        }
        catch (TaskCanceledException)
        {
            return BuildFallbackTheme(profession, "Gemini API request timed out.");
        }
        catch (Exception ex)
        {
            return BuildFallbackTheme(profession, $"Gemini error: {ex.Message}");
        }
    }

    /// <summary>
    /// Returns a sensible default theme so onboarding always succeeds
    /// even when the AI is unavailable.
    /// </summary>
    private static UiTheme BuildFallbackTheme(string profession, string reason)
    {
        return new UiTheme
        {
            Profession = profession,
            PrimaryColor = "#84cc16",
            SecondaryColor = "#1e293b",
            DashboardWidgets = new List<string> { "Overview", "Students", "Courses", "Assessments" },
            Terminology = new Dictionary<string, string>
            {
                { "Student", "Student" },
                { "Class", "Class" },
                { "Trainer", profession }
            },
            WelcomeMessage = $"Welcome to your {profession} portal!"
        };
    }

    // ── Gemini response DTOs ──────────────────────────────────────────────────

    private class GeminiResponse
    {
        public Candidate[]? Candidates { get; set; }
    }

    private class Candidate
    {
        public Content? Content { get; set; }
    }

    private class Content
    {
        public Part[]? Parts { get; set; }
    }

    private class Part
    {
        public string? Text { get; set; }
    }
}
