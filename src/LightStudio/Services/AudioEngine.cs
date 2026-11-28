using NAudio.Wave;

namespace LightStudio.Services;

/// <summary>Audio playback service. Device output is managed by NAudio.</summary>
public sealed class AudioEngine : IDisposable
{
    private IWavePlayer? _output;
    private AudioFileReader? _reader;
    public bool IsLoaded => _reader is not null;
    public bool IsPlaying => _output?.PlaybackState == PlaybackState.Playing;
    public TimeSpan Position => _reader?.CurrentTime ?? TimeSpan.Zero;
    public TimeSpan Duration => _reader?.TotalTime ?? TimeSpan.Zero;
    public event EventHandler? PlaybackStopped;

    public void Load(string path)
    {
        Stop();
        _output?.Dispose();
        _reader?.Dispose();
        _reader = new AudioFileReader(path);
        _output = new WaveOutEvent();
        _output.Init(_reader);
        _output.PlaybackStopped += (_, _) => PlaybackStopped?.Invoke(this, EventArgs.Empty);
    }

    public void Play()
    {
        if (_output is null) throw new InvalidOperationException("Сначала выберите аудиофайл.");
        _output.Play();
    }

    public void Pause() => _output?.Pause();
    public void Stop()
    {
        _output?.Stop();
        if (_reader is not null) _reader.CurrentTime = TimeSpan.Zero;
    }

    public void Seek(TimeSpan position)
    {
        if (_reader is null) return;
        _reader.CurrentTime = position < TimeSpan.Zero ? TimeSpan.Zero :
            position > _reader.TotalTime ? _reader.TotalTime : position;
    }

    public void Dispose()
    {
        _output?.Dispose();
        _reader?.Dispose();
    }
}