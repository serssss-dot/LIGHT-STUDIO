using LightStudio.Models;

namespace LightStudio.Services;

public static class FixtureLibrary
{
    public static IReadOnlyList<Fixture> Templates { get; } =
    [
        new() { Name = "LED PAR RGB", Type = "RGB", ChannelCount = 3 },
        new() { Name = "LED PAR RGBW", Type = "RGBW", ChannelCount = 4 },
        new() { Name = "Moving Head 16CH", Type = "Moving Head", ChannelCount = 16 },
        new() { Name = "Beam 14CH", Type = "Beam", ChannelCount = 14 },
        new() { Name = "Wash 12CH", Type = "Wash", ChannelCount = 12 },
        new() { Name = "Strobe 2CH", Type = "Strobe", ChannelCount = 2 }
    ];

    public static Fixture Create(string type, int address)
    {
        var template = Templates.FirstOrDefault(x => x.Type == type || x.Name == type)
            ?? Templates[0];
        return new Fixture
        {
            Name = $"{template.Name} {address:000}",
            Type = template.Type,
            StartAddress = address,
            ChannelCount = template.ChannelCount
        };
    }
}