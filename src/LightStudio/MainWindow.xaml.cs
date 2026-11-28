using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;

namespace LightStudio;

public partial class MainWindow : Window
{
    private int _fixtureCount = 5;
    private int _markerCount;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void AddFixture_Click(object sender, RoutedEventArgs e)
    {
        _fixtureCount++;
        var button = new Button
        {
            Content = $"LED PAR {_fixtureCount:00}",
            Height = 76,
            Margin = new Thickness(4)
        };
        button.Click += Fixture_Click;
        FixtureGrid.Children.Add(button);
    }

    private void Fixture_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button)
            button.Background = button.Background.ToString() == "#FFFF6A2A"
                ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(41, 47, 57))
                : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 106, 42));
    }

    private void MasterSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (MasterValue is not null)
            MasterValue.Text = $"{(int)e.NewValue}%";
    }

    private void Blackout_Click(object sender, RoutedEventArgs e)
    {
        MasterSlider.Value = 0;
    }

    private void Scene_Click(object sender, RoutedEventArgs e)
    {
        MasterSlider.Value = 100;
        if (sender is Button button)
            Title = $"LIGHT STUDIO — {button.Content}";
    }

    private void OpenAudio_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите музыкальный файл",
            Filter = "Аудио|*.mp3;*.wav;*.wma;*.m4a;*.aac|Все файлы|*.*"
        };
        if (dialog.ShowDialog() == true)
            AudioLabel.Text = System.IO.Path.GetFileName(dialog.FileName);
    }

    private void Play_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show("Аудиодвижок подключим на следующем этапе.", "LIGHT STUDIO");

    private void Stop_Click(object sender, RoutedEventArgs e) =>
        Title = "LIGHT STUDIO";

    private void AddMarker_Click(object sender, RoutedEventArgs e)
    {
        _markerCount++;
        MarkerPanel.Children.Add(new Border
        {
            Background = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(255, 106, 42)),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(8, 6, 8, 6),
            Margin = new Thickness(0, 4, 0, 4),
            Child = new TextBlock { Text = $"Маркер {_markerCount}  ·  Действие не назначено" }
        });
    }
}
