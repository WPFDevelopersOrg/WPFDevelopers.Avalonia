using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Layout;
using Avalonia.Media;

namespace WPFDevelopers.Avalonia.Controls
{
    public enum TimelineMode
    {
        Start,
        Alternate,
        End
    }

    public enum TimelineItemPosition
    {
        Auto,
        Start,
        End
    }

    [PseudoClasses(":horizontal")]
    public class Timeline : ItemsControl
    {
        public static readonly StyledProperty<Orientation> OrientationProperty =
            AvaloniaProperty.Register<Timeline, Orientation>(nameof(Orientation), Orientation.Vertical,
                validate: value => value == Orientation.Vertical || value == Orientation.Horizontal);

        public static readonly StyledProperty<TimelineMode> ModeProperty =
            AvaloniaProperty.Register<Timeline, TimelineMode>(nameof(Mode), TimelineMode.Start,
                validate: value => Enum.IsDefined(value));

        public static readonly StyledProperty<bool> ReverseProperty =
            AvaloniaProperty.Register<Timeline, bool>(nameof(Reverse));

        public static readonly StyledProperty<double> ItemSpacingProperty =
            AvaloniaProperty.Register<Timeline, double>(nameof(ItemSpacing), 20,
                validate: IsValidLength);

        public static readonly StyledProperty<IBrush?> LineBrushProperty =
            AvaloniaProperty.Register<Timeline, IBrush?>(nameof(LineBrush));

        public static readonly StyledProperty<double> LineThicknessProperty =
            AvaloniaProperty.Register<Timeline, double>(nameof(LineThickness), 2,
                validate: IsValidLength);

        public Orientation Orientation
        {
            get => GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        public TimelineMode Mode
        {
            get => GetValue(ModeProperty);
            set => SetValue(ModeProperty, value);
        }

        public bool Reverse
        {
            get => GetValue(ReverseProperty);
            set => SetValue(ReverseProperty, value);
        }

        public double ItemSpacing
        {
            get => GetValue(ItemSpacingProperty);
            set => SetValue(ItemSpacingProperty, value);
        }

        public IBrush? LineBrush
        {
            get => GetValue(LineBrushProperty);
            set => SetValue(LineBrushProperty, value);
        }

        public double LineThickness
        {
            get => GetValue(LineThicknessProperty);
            set => SetValue(LineThicknessProperty, value);
        }

        protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        {
            return new TimelineItem();
        }

        protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
        {
            return NeedsContainer<TimelineItem>(item, out recycleKey);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == OrientationProperty)
                PseudoClasses.Set(":horizontal", Orientation == Orientation.Horizontal);

            if (change.Property == OrientationProperty || change.Property == ModeProperty ||
                change.Property == ReverseProperty || change.Property == ItemSpacingProperty ||
                change.Property == LineBrushProperty || change.Property == LineThicknessProperty)
                InvalidateTimeline();
        }

        internal static bool IsValidLength(double value)
        {
            return double.IsFinite(value) && value >= 0;
        }

        internal void InvalidateTimeline()
        {
            ItemsPanelRoot?.InvalidateMeasure();
            (ItemsPanelRoot as TimelinePanel)?.InvalidateConnectors();
        }
    }
}
