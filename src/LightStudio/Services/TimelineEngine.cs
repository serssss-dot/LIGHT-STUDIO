using LightStudio.Models;

namespace LightStudio.Services;

public sealed class TimelineEngine
{
    private readonly HashSet<Guid> _fired = [];
    public event EventHandler<TimelineCue>? CueReached;

    public void Reset() => _fired.Clear();

    public void Update(TimeSpan position, IEnumerable<TimelineCue> cues)
    {
        foreach (var cue in cues.OrderBy(x => x.TimeSeconds))
        {
            if (cue.TimeSeconds <= position.TotalSeconds && _fired.Add(cue.Id))
                CueReached?.Invoke(this, cue);
        }
    }
}