using LightStudio.Models;

namespace LightStudio.Services;

/// <summary>One DMX512 universe with one-based channel addressing.</summary>
public sealed class DmxUniverse
{
    public const int SlotCount = 512;
    private readonly byte[] _data = new byte[SlotCount];
    private readonly object _sync = new();

    public event EventHandler<byte[]>? Changed;

    public byte[] Snapshot()
    {
        lock (_sync) return (byte[])_data.Clone();
    }

    public void Clear()
    {
        lock (_sync) Array.Clear(_data);
        Changed?.Invoke(this, Snapshot());
    }

    public void Set(int address, byte value)
    {
        ValidateAddress(address);
        lock (_sync) _data[address - 1] = value;
        Changed?.Invoke(this, Snapshot());
    }

    public void Apply(Fixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        if (!fixture.Enabled || fixture.Universe != 1) return;

        var start = fixture.StartAddress;
        if (fixture.ChannelCount < 1 || start < 1 || start + fixture.ChannelCount - 1 > SlotCount)
            throw new InvalidOperationException($"Прибор {fixture.Name}: неверный DMX-адрес или число каналов.");

        lock (_sync)
        {
            if (fixture.ChannelCount == 3)
            {
                _data[start - 1] = fixture.Red;
                _data[start] = fixture.Green;
                _data[start + 1] = fixture.Blue;
            }
            else
            {
                _data[start - 1] = fixture.Dimmer;
                if (fixture.ChannelCount >= 4)
                {
                    _data[start] = fixture.Red;
                    _data[start + 1] = fixture.Green;
                    _data[start + 2] = fixture.Blue;
                }
            }
        }

        Changed?.Invoke(this, Snapshot());
    }

    private static void ValidateAddress(int address)
    {
        if (address is < 1 or > SlotCount)
            throw new ArgumentOutOfRangeException(nameof(address), "DMX-адрес должен быть от 1 до 512.");
    }
}
