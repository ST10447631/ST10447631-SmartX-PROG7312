namespace SmartX.Application.Interfaces;

// Devices the demo keep-alive does NOT send heartbeats for. A silenced device times out and
// shows as Down, which lets a relay be failed on camera.
public interface ISilencedDevices
{
    bool Silence(string deviceMac);      // true if newly silenced
    bool Unsilence(string deviceMac);    // true if it was silenced
    bool IsSilenced(string deviceMac);
    IReadOnlyCollection<string> GetAll();
}
//---------------------------------------------------------------------------EOF---------------------------------------------------------------------------//