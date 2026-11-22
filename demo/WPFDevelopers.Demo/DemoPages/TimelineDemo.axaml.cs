using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using WPFDevelopers.Avalonia.Controls;

namespace WPFDevelopers.Demo.DemoPages;

public partial class TimelineDemo : UserControl
{
    private int _step;

    public TimelineDemo()
    {
        InitializeComponent();
        AddStep();
        AddStep();
        AddStep();
    }

    private void OnLayoutChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (InteractiveTimeline == null || OrientationBox == null || ModeBox == null)
            return;

        InteractiveTimeline.Orientation = OrientationBox.SelectedIndex == 1
            ? Orientation.Horizontal : Orientation.Vertical;
        InteractiveTimeline.Mode = (TimelineMode)ModeBox.SelectedIndex;
    }

    private void OnAdd(object? sender, RoutedEventArgs e)
    {
        AddStep();
    }

    private void AddStep()
    {
        CompletePending();
        _step++;
        InteractiveTimeline.Items.Add(new TimelineItem
        {
            Label = $"Step {_step}",
            Content = $"Process event {_step}",
            IsLoading = true
        });
    }

    private void OnRemove(object? sender, RoutedEventArgs e)
    {
        if (InteractiveTimeline.Items.Count > 0)
            InteractiveTimeline.Items.RemoveAt(InteractiveTimeline.Items.Count - 1);
    }

    private void OnComplete(object? sender, RoutedEventArgs e)
    {
        CompletePending();
    }

    private void CompletePending()
    {
        foreach (var item in InteractiveTimeline.Items)
        {
            if (item is TimelineItem timelineItem)
                timelineItem.IsLoading = false;
        }
    }
}
