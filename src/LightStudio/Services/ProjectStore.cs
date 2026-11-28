using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using LightStudio.Models;

namespace LightStudio.Services;

public sealed class ProjectStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task SaveAsync(ShowProject project, string path, CancellationToken token = default)
    {
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, project, Options, token);
    }

    public async Task<ShowProject> LoadAsync(string path, CancellationToken token = default)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<ShowProject>(stream, Options, token)
            ?? throw new InvalidDataException("Файл проекта пуст или повреждён.");
    }
}