using SmartX.Client.Models;

namespace SmartX.Client.Services;

// Holds the Sensor Ingestion form and list for the browser session (scoped), so a half-filled
// form and the last messages survive navigating to another page and back.
public sealed class SensorRegistrationState
{
    public SensorRegistrationRequest Registration { get; set; } = new();
    public List<SensorResponse>? Sensors { get; set; }
    public string? RegisterMessage { get; set; }
    public string? UploadMessage { get; set; }
    public string UploadTargetMac { get; set; } = "";
    public bool ConnectionLost { get; set; }
}