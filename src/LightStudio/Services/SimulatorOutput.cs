namespace LightStudio.Services;

/// <summary>
/// Safe offline DMX output. It validates universe/frame sizes and keeps the
/// latest frame available for the UI and future hardware drivers.
/// No USB device is opened by this simulator.
/// </summary>
public sealed class SimulatorOutput : ILightingOutput
{
    private readonly object _sync = new();
    private readonly Dictionary<int, byte[]> _universes = new();
    private bool _connected;

    public string Name => "DMX Simulator";
    public bool IsConnected => _connected;
    public event EventHandler<DmxFrameEventArgs>? FrameSent;

    public Task ConnectAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        _connected = true;
        return Task.CompletedTask;
    }

    public Task SendAsync(int universe, ReadOnlyMemory<byte> dmx, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!_connected) throw new InvalidOperationException("DMX simulator is not connected.");
        if (universe < 1) throw new ArgumentOutOfRangeException(nameof(universe));
        if (dmx.Length != DmxUniverse.SlotCount)
            throw new ArgumentException("A DMX frame must contain exactly 512 channels.", nameof(dmx));

        var copy = dmx.ToArray();
        lock (_sync) _universes[universe] = copy;
        FrameSent?.Invoke(this, new DmxFrameEventArgs(universe, copy));
        return Task.CompletedTask;
    }

    public byte[] GetLastFrame(int universe)
    {
        lock (_sync)
            return _universes.TryGetValue(universe, out var frame)
                ? (byte[])frame.Clone()
                : new byte[DmxUniverse.SlotCount];
    }

    public Task DisconnectAsync(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        _connected = false;
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _connected = false;
        lock (_sync) _universes.Clear();
    }
}

public sealed class DmxFrameEventArgs(int universe, byte[] frame) : EventArgs
{
    public int Universe { get; } = universe;
    public byte[] Frame { get; } = (byte[])frame.Clone();
}
