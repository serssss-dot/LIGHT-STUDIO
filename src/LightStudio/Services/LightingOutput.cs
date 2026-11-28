namespace LightStudio.Services;

/// <summary>
/// Abstraction for DMX transports. The simulator is currently the only
/// implemented output; hardware drivers will be added after protocol validation.
/// </summary>
public interface ILightingOutput : IDisposable
{
    string Name { get; }
    bool IsConnected { get; }
    Task ConnectAsync(CancellationToken token = default);
    Task SendAsync(int universe, ReadOnlyMemory<byte> dmx, CancellationToken token = default);
    Task DisconnectAsync(CancellationToken token = default);
}
