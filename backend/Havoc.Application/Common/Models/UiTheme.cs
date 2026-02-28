using System.Text.Json.Serialization;

namespace Havoc.Application.Common.Models;

public class UiTheme
{
    [JsonPropertyName("profession")]
    public string Profession { get; set; } = string.Empty;

    [JsonPropertyName("primaryColor")]
    public string PrimaryColor { get; set; } = "#3a4a9b";

    [JsonPropertyName("secondaryColor")]
    public string SecondaryColor { get; set; } = "#4cba08";

    [JsonPropertyName("dashboardWidgets")]
    public List<string> DashboardWidgets { get; set; } = new();

    [JsonPropertyName("terminology")]
    public Dictionary<string, string> Terminology { get; set; } = new();

    [JsonPropertyName("welcomeMessage")]
    public string WelcomeMessage { get; set; } = string.Empty;
}
