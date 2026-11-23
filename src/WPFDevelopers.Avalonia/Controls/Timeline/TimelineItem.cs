using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;

namespace WPFDevelopers.Avalonia.Controls
{
    [TemplatePart("PART_Layout", typeof(TimelineItemPanel))]
    [PseudoClasses(":horizontal", ":loading", ":custom-dot")]
    public class TimelineItem : ContentControl
    {
        public static readonly StyledProperty<object?> LabelProperty =
            AvaloniaProperty.Register<TimelineItem, object?>(nameof(Label));

        public static readonly StyledProperty<IDataTemplate?> LabelTemplateProperty =
            AvaloniaProperty.Register<TimelineItem, IDataTemplate?>(nameof(LabelTemplate));

        public static readonly StyledProperty<object?> DotProperty =
            AvaloniaProperty.Register<TimelineItem, object?>(nameof(Dot));

        public static readonly StyledProperty<IDataTemplate?> DotTemplateProperty =
            AvaloniaProperty.Register<TimelineItem, IDataTemplate?>(nameof(DotTemplate));

        public static readonly StyledProperty<IBrush?> DotBrushProperty =
            AvaloniaProperty.Register<TimelineItem, IBrush?>(nameof(DotBrush));

        public static readonly StyledProperty<bool> IsLoadingProperty =
            AvaloniaProperty.Register<TimelineItem, bool>(nameof(IsLoading));

        public static readonly StyledProperty<TimelineItemPosition> PositionProperty =
            AvaloniaProperty.Register<TimelineItem, TimelineItemPosition>(nameof(Position),
                TimelineItemPosition.Auto, validate: value => Enum.IsDefined(value));

        public static readonly DirectProperty<TimelineItem, Orientation> OrientationProperty =
            AvaloniaProperty.RegisterDirect<TimelineItem, Orientation>(nameof(Orientation), item => item.Orientation);

        public static readonly DirectProperty<TimelineItem, TimelineItemPosition> ActualPositionProperty =
            AvaloniaProperty.RegisterDirect<TimelineItem, TimelineItemPosition>(nameof(ActualPosition),
                item => item.ActualPosition);

        private Orientation _orientation = Orientation.Vertical;
        private TimelineItemPosition _actualPosition = TimelineItemPosition.Start;

        public object? Label
        {
            get => GetValue(LabelProperty);
            set => SetValue(LabelProperty, value);
        }

        public IDataTemplate? LabelTemplate
        {
            get => GetValue(LabelTemplateProperty);
            set => SetValue(LabelTemplateProperty, value);
        }

        public object? Dot
        {
            get => GetValue(DotProperty);
            set => SetValue(DotProperty, value);
        }

        public IDataTemplate? DotTemplate
        {
            get => GetValue(DotTemplateProperty);
            set => SetValue(DotTemplateProperty, value);
        }

        public IBrush? DotBrush
        {
            get => GetValue(DotBrushProperty);
            set => SetValue(DotBrushProperty, value);
        }

        public bool IsLoading
        {
            get => GetValue(IsLoadingProperty);
            set => SetValue(IsLoadingProperty, value);
        }

        public TimelineItemPosition Position
        {
            get => GetValue(PositionProperty);
            set => SetValue(PositionProperty, value);
        }

        public Orientation Orientation => _orientation;
        public TimelineItemPosition ActualPosition => _actualPosition;

        internal TimelineItemPanel? LayoutPanel { get; private set; }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);
            LayoutPanel = e.NameScope.Find<TimelineItemPanel>("PART_Layout");
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == IsLoadingProperty)
                PseudoClasses.Set(":loading", IsLoading);
            if (change.Property == DotProperty || change.Property == DotTemplateProperty)
                PseudoClasses.Set(":custom-dot", Dot != null || DotTemplate != null);

            if (change.Property == LabelProperty || change.Property == LabelTemplateProperty ||
                change.Property == DotProperty || change.Property == DotTemplateProperty ||
                change.Property == IsLoadingProperty || change.Property == PositionProperty)
            {
                LayoutPanel?.InvalidateMeasure();
                InvalidateMeasure();
                (ItemsControl.ItemsControlFromItemContainer(this) as Timeline)?.InvalidateTimeline();
            }
        }

        internal void UpdateLayout(Orientation orientation, TimelineItemPosition position)
        {
            if (_orientation == orientation && _actualPosition == position)
                return;

            SetAndRaise(OrientationProperty, ref _orientation, orientation);
            SetAndRaise(ActualPositionProperty, ref _actualPosition, position);
            PseudoClasses.Set(":horizontal", orientation == Orientation.Horizontal);
            LayoutPanel?.InvalidateMeasure();
            InvalidateMeasure();
        }
    }
}
