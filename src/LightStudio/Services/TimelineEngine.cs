using LightStudio.Models;

namespace LightStudio.Services;

/// <summary>Fires each cue once per playback pass and supports deterministic seeking.</summary>
public sealed class TimelineEngine
{
    private readonly HashSet<Guid> _fired = [];
    public event EventHandler<TimelineCue>? CueReached;

    public void Reset() => _fired.Clear();

    public void Seek(TimeSpan position, IEnumerable<TimelineCue> cues)
    {
        _fired.Clear();
        foreach (var cue in cues)
            if (cue.TimeSeconds <= position.TotalSeconds)
                _fired.Add(cue.Id);
    }

    public void Update(TimeSpan position, IEnumerable<TimelineCue> cues)
    {
        foreach (var cue in cues.OrderBy(x => x.TimeSeconds))
        {
            if (cue.TimeSeconds <= position.TotalSeconds && _fired.Add(cue.Id))
                CueReached?.Invoke(this, cue);
        }
    }
}
