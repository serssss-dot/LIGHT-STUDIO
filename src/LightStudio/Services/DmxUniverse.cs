using LightStudio.Models;

namespace LightStudio.Services;

/// <summary>512-slot DMX universe. Values are always clamped to byte range.</summary>
public sealed class DmxUniverse
{
    public const int SlotCount = 512;
    private readonly byte[] _data = new byte[SlotCount];
    public event EventHandler<byte[]>? Changed;
    public byte[] Snapshot() => (byte[])_data.Clone();

    public void Clear()
    {
        Array.Clear(_data);
        Changed?.Invoke(this, Snapshot());
    }

    public void Set(int address, byte value)
    {
        if (address is < 1 or > SlotCount) throw new ArgumentOutOfRangeException(nameof(address));
        _data[address - 1] = value;
        Changed?.Invoke(this, Snapshot());
    }

    public void Apply(Fixture fixture)
    {
        if (!fixture.Enabled) return;
        if (fixture.Universe != 1) return; // Multi-universe routing is handled by the output layer.
        var start = fixture.StartAddress;
        if (start < 1 || start + fixture.ChannelCount - 1 > SlotCount)
            throw new InvalidOperationException($"Прибор {fixture.Name}: неверный DMX-адрес.");

        Set(start, fixture.Dimmer);
        if (fixture.ChannelCount >= 4) Set(start + 1, fixture.Red);
        if (fixture.ChannelCount >= 4) Set(start + 2, fixture.Green);
        if (fixture.ChannelCount >= 4) Set(start + 3, fixture.Blue);
        else if (fixture.ChannelCount >= 3)
        {
            Set(start, fixture.Red);
            Set(start + 1, fixture.Green);
            Set(start + 2, fixture.Blue);
        }
    }
}