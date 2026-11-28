namespace LightStudio.Services;

/// <summary>
/// Hardware abstraction. Simulator is safe to use without connected fixtures.
/// A real FC driver must only be added after its protocol/SDK is verified.
/// </summary>
public interface ILightingOutput : IDisposable
{
    string Name { get; }
    bool IsConnected { get; }
    Task ConnectAsync(CancellationToken token = default);
    Task SendAsync(int universe, ReadOnlyMemory<byte> dmx, CancellationToken token = default);
    Task DisconnectAsync(CancellationToken token = default);
}

public sealed class SimulatorOutput : ILightingOutput
{
    public string Name => "DMX Simulator";
    public bool IsConnected { get; private set; }
    public byte[] LastFrame { get; private set; } = new byte[512];
    public event EventHandler<byte[]>? FrameReceived;

    public Task ConnectAsync(CancellationToken token = default)
    {
        IsConnected = true;
        return Task.CompletedTask;
    }

    public Task SendAsync(int universe, ReadOnlyMemory<byte> dmx, CancellationToken token = default)
    {
        if (!IsConnected) throw new InvalidOperationException("Симулятор не подключён.");
        if (universe < 1 || dmx.Length != 512) throw new ArgumentException("Ожидается DMX universe из 512 каналов.");
        LastFrame = dmx.ToArray();
        FrameReceived?.Invoke(this, LastFrame);
        return Task.CompletedTask;
    }

    public Task DisconnectAsync(CancellationToken token = default)
    {
        IsConnected = false;
        return Task.CompletedTask;
    }

    public void Dispose() => IsConnected = false;
}