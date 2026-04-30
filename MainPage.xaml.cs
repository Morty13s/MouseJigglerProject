using MouseJiggler.Models;
using MouseJiggler.Services;
using System.Collections.ObjectModel;

namespace MouseJiggler;

public partial class MainPage : ContentPage
{
    private readonly WindowEnumerator _enumerator = new();
    private readonly JigglerService _jiggler = new();

    public ObservableCollection<WindowItem> Windows { get; } = [];

    public MainPage()
    {
        InitializeComponent();
        BindingContext = this;

        _jiggler.AutoStopped += OnAutoStopped;

        RefreshWindows();
    }

    private void RefreshWindows()
    {
        Windows.Clear();
        foreach (var w in _enumerator.GetVisibleWindows())
            Windows.Add(w);
        UpdateSelectionCount();
    }

    private void OnRefreshClicked(object? sender, EventArgs e) => RefreshWindows();

    private void OnWindowCheckedChanged(object? sender, CheckedChangedEventArgs e) =>
        UpdateSelectionCount();

    private void UpdateSelectionCount()
    {
        int count = Windows.Count(w => w.IsSelected);
        SelectionCountLabel.Text = count > 0 ? $"({count} selected)" : string.Empty;
    }

    private void OnIntervalTypeChanged(object? sender, CheckedChangedEventArgs e)
    {
        FixedPanel.IsVisible = FixedRadio.IsChecked;
        RandomPanel.IsVisible = RandomRadio.IsChecked;
    }

    private void OnStartClicked(object? sender, EventArgs e) => StartJiggler();
    private void OnStopClicked(object? sender, EventArgs e) => StopJiggler();

    private void OnAutoStopped() => StopJiggler();

    private void StartJiggler()
    {
        bool useRandom = RandomRadio.IsChecked;

        double.TryParse(FixedEntry.Text, out double fixedSec);
        double.TryParse(MinEntry.Text, out double minSec);
        double.TryParse(MaxEntry.Text, out double maxSec);

        if (fixedSec < 0.5) fixedSec = 5;
        if (minSec < 0.5) minSec = 3;
        if (maxSec <= minSec) maxSec = minSec + 5;

        _jiggler.Start(Windows, useRandom, fixedSec, minSec, maxSec);
        SetRunningState(true);
    }

    private void StopJiggler()
    {
        _jiggler.Stop();
        SetRunningState(false);
    }

    private void SetRunningState(bool running)
    {
        StatusDot.Color = running ? Colors.LimeGreen : Colors.Red;
        StatusLabel.Text = running ? "Running" : "Stopped";
        StartButton.IsEnabled = !running;
        StopButton.IsEnabled = running;
        RefreshButton.IsEnabled = !running;
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _jiggler.AutoStopped -= OnAutoStopped;
        _jiggler.Stop();
    }
}
