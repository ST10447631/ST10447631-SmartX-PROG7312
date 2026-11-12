using SmartX.Application.Interfaces;

namespace SmartX.Application.Services;

public class SilencedDevices : ISilencedDevices
{
    // ESP32-014 starts silent, as in Part 2, so a fresh start still shows one Disconnected node.
    private readonly HashSet<string> _silenced = new(StringComparer.Ordinal) { "ESP32-014" };

    // HashSet is not thread-safe and the worker and the API read and write it together.
    private readonly Lock _lock = new();

    public bool Silence(string deviceMac)
    {
        lock (_lock) return _silenced.Add(deviceMac);
    }

    public bool Unsilence(string deviceMac)
    {
        lock (_lock) return _silenced.Remove(deviceMac);
    }

    public bool IsSilenced(string deviceMac)
    {
        lock (_lock) return _silenced.Contains(deviceMac);
    }

    public IReadOnlyCollection<string> GetAll()
    {
        lock (_lock) return _silenced.OrderBy(m => m, StringComparer.Ordinal).ToList();
    }
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//