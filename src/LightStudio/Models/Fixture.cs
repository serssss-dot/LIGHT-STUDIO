namespace LightStudio.Models;

public sealed class Fixture
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "LED PAR";
    public string Type { get; set; } = "RGB";
    public int Universe { get; set; } = 1;
    public int StartAddress { get; set; } = 1;
    public int ChannelCount { get; set; } = 3;
    public bool Enabled { get; set; } = true;
    public byte Red { get; set; }
    public byte Green { get; set; }
    public byte Blue { get; set; }
    public byte Dimmer { get; set; } = 255;
}