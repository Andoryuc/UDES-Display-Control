using System.Text.Json.Serialization;

namespace UDES.DisplayControl.Models;

public class SavedShortcut
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string BrowserOrApp { get; set; } = string.Empty;
    public string ExecutablePath { get; set; } = string.Empty;
    public string TargetUrl { get; set; } = string.Empty;
    public string CreatedAt { get; set; } = string.Empty;

    [JsonIgnore]
    public string TargetUrlDisplay => string.IsNullOrWhiteSpace(TargetUrl)
        ? "Aplicación local (sin URL)"
        : TargetUrl;
}
