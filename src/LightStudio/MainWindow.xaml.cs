using System.IO;
using LightStudio.Models;
using LightStudio.Services;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace LightStudio;

public partial class MainWindow : Window
{
    private readonly AudioEngine _audio = new();
    private readonly ProjectStore _store = new();
    private readonly DmxUniverse _universe = new();
    private readonly SimulatorOutput _output = new();
    private readonly TimelineEngine _timeline = new();
    private readonly ShowProject _project = new();
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(30) };
    private int _fixtureCount = 5;
    private int _markerCount;
    private byte _masterDimmer = 255;
    private bool _updatingTransport;

    public MainWindow()
    {
        InitializeComponent();
        _project.Fixtures.AddRange(new[]
        {
            FixtureLibrary.Create("Moving Head", 1),
            FixtureLibrary.Create("RGB", 20),
            FixtureLibrary.Create("Beam", 30),
            FixtureLibrary.Create("Wash", 50),
            FixtureLibrary.Create("Strobe", 70)
        });
        RenderFixtures();
        _output.ConnectAsync().GetAwaiter().GetResult();
        _output.FrameSent += (_, frame) => Dispatcher.Invoke(() =>
            PlaybackStatus.Text = $"DMX SIMULATOR · Universe {frame.Universe} · 512 каналов");
        _timeline.CueReached += Timeline_CueReached;
        _clock.Tick += Clock_Tick;
        _clock.Start();
        Closed += (_, _) => { _clock.Stop(); _audio.Dispose(); _output.Dispose(); };
    }

    private void Clock_Tick(object? sender, EventArgs e)
    {
        if (!_audio.IsLoaded) return;
        _timeline.Update(_audio.Position, _project.Cues);
        _updatingTransport = true;
        PositionSlider.Maximum = Math.Max(1, _audio.Duration.TotalSeconds);
        PositionSlider.Value = Math.Clamp(_audio.Position.TotalSeconds, 0, PositionSlider.Maximum);
        CurrentTimeLabel.Text = _audio.Position.ToString(@"mm\:ss");
        DurationLabel.Text = _audio.Duration.ToString(@"mm\:ss");
        _updatingTransport = false;
        Title = $"LIGHT STUDIO — {_audio.Position.ToString(@"mm\:ss")} / {_audio.Duration.ToString(@"mm\:ss")}";
    }

    private async void Timeline_CueReached(object? sender, TimelineCue cue)
    {
        PlaybackStatus.Text = $"СРАБОТАЛО: {cue.Name} · {TimeSpan.FromSeconds(cue.TimeSeconds):mm\\:ss}";
        foreach (var fixture in _project.Fixtures)
        {
            fixture.Red = cue.Red;
            fixture.Green = cue.Green;
            fixture.Blue = cue.Blue;
            fixture.Dimmer = cue.Dimmer;
        }
        SendCurrentFrame();
    }

    private void AddFixture_Click(object sender, RoutedEventArgs e)
    {
        _fixtureCount++;
        var fixture = FixtureLibrary.Create("RGB", 1 + ((_fixtureCount - 1) * 4));
        fixture.Name = $"LED PAR {_fixtureCount:00}";
        _project.Fixtures.Add(fixture);
        RenderFixtures();
    }


    private void RenderFixtures()
    {
        FixtureGrid.Children.Clear();
        foreach (var fixture in _project.Fixtures)
        {
            var button = new Button
            {
                Content = $"{fixture.Name}\\n{fixture.Type} · DMX {fixture.StartAddress}",
                Height = 76,
                Margin = new Thickness(4),
                Tag = fixture.Id,
                Background = fixture.Dimmer > 0
                    ? new SolidColorBrush(Color.FromRgb(255, 106, 42))
                    : new SolidColorBrush(Color.FromRgb(41, 47, 57))
            };
            button.Click += Fixture_Click;
            FixtureGrid.Children.Add(button);
        }
    }

    private void PositionSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingTransport || !_audio.IsLoaded) return;
        _audio.Seek(TimeSpan.FromSeconds(e.NewValue));
        _timeline.Seek(_audio.Position, _project.Cues);
        CurrentTimeLabel.Text = _audio.Position.ToString(@"mm\:ss");
    }

    private void Fixture_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        if (button.Tag is not Guid fixtureId) return;
        var fixture = _project.Fixtures.FirstOrDefault(x => x.Id == fixtureId);
        if (fixture is null) return;
        var isOn = button.Background.ToString() != "#FFFF6A2A";
        button.Background = isOn
            ? new SolidColorBrush(Color.FromRgb(255, 106, 42))
            : new SolidColorBrush(Color.FromRgb(41, 47, 57));
        fixture.Red = isOn ? (byte)255 : (byte)0;
        fixture.Green = isOn ? (byte)255 : (byte)0;
        fixture.Blue = isOn ? (byte)255 : (byte)0;
        fixture.Dimmer = isOn ? _masterDimmer : (byte)0;
        SendCurrentFrame();
        PlaybackStatus.Text = $"{fixture.Name}: {(isOn ? "ВКЛ" : "ВЫКЛ")}";
    }

    private void MasterSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (MasterValue is not null) MasterValue.Text = $"{(int)e.NewValue}%";
        _masterDimmer = (byte)Math.Clamp((int)(e.NewValue * 2.55), 0, 255);
        if (IsLoaded) SendCurrentFrame();
    }

    private void SendCurrentFrame()
    {
        _universe.Clear();
        foreach (var fixture in _project.Fixtures)
        {
            var outputFixture = new Fixture
            {
                Id = fixture.Id, Name = fixture.Name, Type = fixture.Type,
                Universe = fixture.Universe, StartAddress = fixture.StartAddress,
                ChannelCount = fixture.ChannelCount, Enabled = fixture.Enabled,
                Red = fixture.Red, Green = fixture.Green, Blue = fixture.Blue,
                Dimmer = (byte)(fixture.Dimmer * _masterDimmer / 255)
            };
            try { _universe.Apply(outputFixture); }
            catch (InvalidOperationException) { PlaybackStatus.Text = $"ОШИБКА АДРЕСА: {fixture.Name}"; }
        }
        _ = _output.SendAsync(1, _universe.Snapshot());
    }

    private void Blackout_Click(object sender, RoutedEventArgs e)
    {
        MasterSlider.Value = 0;
        _universe.Clear();
        _ = _output.SendAsync(1, _universe.Snapshot());
        PlaybackStatus.Text = "BLACKOUT · ВСЕ КАНАЛЫ 0";
    }

    private void Scene_Click(object sender, RoutedEventArgs e)
    {
        MasterSlider.Value = 100;
        if (sender is Button button) Title = $"LIGHT STUDIO — {button.Content}";
    }

    private void OpenAudio_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите музыкальный файл",
            Filter = "Аудио|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.aiff|Все файлы|*.*"
        };
        if (dialog.ShowDialog() != true) return;
        try
        {
            _audio.Load(dialog.FileName);
            _project.AudioFile = dialog.FileName;
            _timeline.Reset();
            AudioLabel.Text = $"{System.IO.Path.GetFileName(dialog.FileName)}  ·  {_audio.Duration.ToString(@"mm\:ss")}";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось открыть аудио", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        try { _audio.Play(); PlaybackStatus.Text = "ВОСПРОИЗВЕДЕНИЕ"; }
        catch (Exception ex) { MessageBox.Show(ex.Message, "LIGHT STUDIO", MessageBoxButton.OK, MessageBoxImage.Information); }
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        _audio.Stop();
        _timeline.Reset();
        PlaybackStatus.Text = "ОСТАНОВЛЕНО";
        Title = "LIGHT STUDIO";
    }

    private void AddMarker_Click(object sender, RoutedEventArgs e)
    {
        _markerCount++;
        var cue = new TimelineCue
        {
            TimeSeconds = _audio.IsLoaded ? _audio.Position.TotalSeconds : 0,
            Name = $"Маркер {_markerCount}",
            Action = "Color"
        };
        _project.Cues.Add(cue);
        RenderCues();
    }

    private async void SaveProject_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "LIGHT STUDIO project|*.lightshow", FileName = "MyShow.lightshow" };
        if (dialog.ShowDialog() != true) return;
        try { await _store.SaveAsync(_project, dialog.FileName); MessageBox.Show("Проект сохранён.", "LIGHT STUDIO"); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async void LoadProject_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "LIGHT STUDIO project|*.lightshow" };
        if (dialog.ShowDialog() != true) return;
        try
        {
            var loaded = await _store.LoadAsync(dialog.FileName);
            _project.Name = loaded.Name;
            _project.AudioFile = loaded.AudioFile;
            _project.Bpm = loaded.Bpm;
            _project.Fixtures = loaded.Fixtures;
            _project.Cues = loaded.Cues;
            RenderFixtures();
            _timeline.Reset();
            _markerCount = _project.Cues.Count;
            RenderCues();
            if (!string.IsNullOrWhiteSpace(_project.AudioFile) && File.Exists(_project.AudioFile))
            {
                _audio.Load(_project.AudioFile);
                AudioLabel.Text = System.IO.Path.GetFileName(_project.AudioFile);
                _updatingTransport = true; PositionSlider.Maximum = Math.Max(1, _audio.Duration.TotalSeconds); PositionSlider.Value = 0; _updatingTransport = false;
                DurationLabel.Text = _audio.Duration.ToString(@"mm\:ss"); CurrentTimeLabel.Text = "00:00";
            }
            MessageBox.Show("Проект загружен.", "LIGHT STUDIO");
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка открытия", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private void RenderCues()
    {
        MarkerPanel.Children.Clear();
        foreach (var cue in _project.Cues.OrderBy(x => x.TimeSeconds).ToList())
        {
            var row = new DockPanel { Margin = new Thickness(2, 3, 2, 3) };
            var remove = new Button
            {
                Content = "УДАЛИТЬ",
                Padding = new Thickness(8, 5, 8, 5),
                Background = new SolidColorBrush(Color.FromRgb(92, 43, 43)),
                Tag = cue.Id
            };
            remove.Click += (_, _) =>
            {
                _project.Cues.RemoveAll(x => x.Id == cue.Id);
                _timeline.Reset();
                RenderCues();
                PlaybackStatus.Text = $"Удалена команда: {cue.Name}";
            };
            DockPanel.SetDock(remove, Dock.Right);
            row.Children.Add(remove);

            var jump = new Button
            {
                Content = $"{TimeSpan.FromSeconds(cue.TimeSeconds).ToString(@"mm\:ss")}   ·   {cue.Name}   ·   {cue.Action}",
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Background = new SolidColorBrush(Color.FromRgb(41, 47, 57)),
                Tag = cue.Id
            };
            jump.Click += (_, _) =>
            {
                _audio.Seek(TimeSpan.FromSeconds(cue.TimeSeconds));
                _timeline.Seek(TimeSpan.FromSeconds(cue.TimeSeconds), _project.Cues);
                _updatingTransport = true;
                PositionSlider.Value = Math.Clamp(cue.TimeSeconds, 0, PositionSlider.Maximum);
                _updatingTransport = false;
                CurrentTimeLabel.Text = TimeSpan.FromSeconds(cue.TimeSeconds).ToString(@"mm\:ss");
            };
            row.Children.Add(jump);
            MarkerPanel.Children.Add(row);
        }
    }

    private void AddCue(string name, byte r, byte g, byte b, byte dimmer)
    {
        var cue = new TimelineCue { TimeSeconds = _audio.IsLoaded ? _audio.Position.TotalSeconds : 0, Name = name, Action = name, Red = r, Green = g, Blue = b, Dimmer = dimmer };
        _project.Cues.Add(cue);
        RenderCues();
        PlaybackStatus.Text = $"Добавлена команда: {name}";
    }
    private void CueWhite_Click(object sender, RoutedEventArgs e) => AddCue("Белый", 255, 255, 255, _masterDimmer);
    private void CueRed_Click(object sender, RoutedEventArgs e) => AddCue("Красный", 255, 0, 0, _masterDimmer);
    private void CueBlue_Click(object sender, RoutedEventArgs e) => AddCue("Синий", 0, 0, 255, _masterDimmer);
    private void CueBlackout_Click(object sender, RoutedEventArgs e) => AddCue("Blackout", 0, 0, 0, 0);
}
