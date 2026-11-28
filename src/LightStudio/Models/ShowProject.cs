namespace LightStudio.Models;

public sealed class ShowProject
{
    public string Name { get; set; } = "Новое шоу";
    public string? AudioFile { get; set; }
    public int Bpm { get; set; } = 120;
    public List<Fixture> Fixtures { get; set; } = [];
    public List<TimelineCue> Cues { get; set; } = [];
}

public sealed class TimelineCue : EventArgs
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public double TimeSeconds { get; set; }
    public string Name { get; set; } = "Новый маркер";
    public string Action { get; set; } = "Blackout";
    public byte Red { get; set; } = 255;
    public byte Green { get; set; } = 255;
    public byte Blue { get; set; } = 255;
    public byte Dimmer { get; set; } = 255;
}