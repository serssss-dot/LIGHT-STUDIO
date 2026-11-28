namespace LightStudio.Services;

/// <summary>
/// Safe offline DMX output. It validates universe/frame sizes and keeps the
/// latest frame available for the UI and future hardware drivers.
/// No USB device is opened by this simulator.
/// </summary>
public sealed class SimulatorOutput : IDisposable
{
    private readonly object _sync = new();
    private readonly Dictionary<int, byte[]> _universes = new();
    private bool _connected;

    public bool IsConnected => _connected;
    public event EventHandler<DmxFrameEventArgs>? FrameSent;

    public Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _connected = true;
        return Task.CompletedTask;
    }

    public Task SendAsync(int universe, byte[] frame, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_connected) throw new InvalidOperationException("DMX simulator is not connected.");
        if (universe < 1) throw new ArgumentOutOfRangeException(nameof(universe));
        if (frame is null || frame.Length != DmxUniverse.SlotCount)
            throw new ArgumentException("A DMX frame must contain exactly 512 channels.", nameof(frame));

        var copy = (byte[])frame.Clone();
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
