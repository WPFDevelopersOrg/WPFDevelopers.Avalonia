using System;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace WPFDevelopers.Avalonia.Controls
{
    [TemplatePart("PART_Indicator", typeof(Border))]
    [TemplatePart("PART_ItemsPresenter", typeof(ItemsPresenter))]
    public class Segmented : ListBox
    {
        public static readonly StyledProperty<Orientation> OrientationProperty =
            AvaloniaProperty.Register<Segmented, Orientation>(nameof(Orientation), Orientation.Horizontal);

        public static readonly StyledProperty<IBrush?> IndicatorBrushProperty =
            AvaloniaProperty.Register<Segmented, IBrush?>(nameof(IndicatorBrush));

        public static readonly StyledProperty<double> AnimationDurationProperty =
            AvaloniaProperty.Register<Segmented, double>(nameof(AnimationDuration), 0.25);

        private Border? _indicator;
        private TranslateTransform? _indicatorTransform;
        private ItemsPresenter? _itemsPresenter;
        private Transitions? _indicatorTransitions;
        private Rect? _indicatorBounds;
        private bool _animateSelection;

        static Segmented()
        {
            OrientationProperty.Changed.AddClassHandler<Segmented>((control, _) => control.OnOrientationChanged());
            AnimationDurationProperty.Changed.AddClassHandler<Segmented>((control, _) => control.UpdateIndicatorTransitions());
        }

        public Segmented()
        {
            SelectionMode = SelectionMode.Single;
            UpdateItemsPanel();
            SelectionChanged += OnSelectionChanged;
            SizeChanged += OnSizeChanged;
            LayoutUpdated += OnLayoutUpdated;
        }

        public Orientation Orientation
        {
            get => GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        public IBrush? IndicatorBrush
        {
            get => GetValue(IndicatorBrushProperty);
            set => SetValue(IndicatorBrushProperty, value);
        }

        public double AnimationDuration
        {
            get => GetValue(AnimationDurationProperty);
            set => SetValue(AnimationDurationProperty, value);
        }

        protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
        {
            return item as SegmentedItem ?? new SegmentedItem();
        }

        protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
        {
            return NeedsContainer<SegmentedItem>(item, out recycleKey);
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            _indicator = e.NameScope.Find<Border>("PART_Indicator");
            _indicatorTransform = _indicator?.RenderTransform as TranslateTransform;
            _itemsPresenter = e.NameScope.Find<ItemsPresenter>("PART_ItemsPresenter");
            _indicatorBounds = null;
            _animateSelection = false;

            UpdateIndicatorTransitions();

            Dispatcher.UIThread.Post(() => UpdateIndicator(false), DispatcherPriority.Render);
        }

        private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            _animateSelection = true;
            Dispatcher.UIThread.Post(() => UpdateIndicator(_animateSelection), DispatcherPriority.Render);
        }

        private void OnSizeChanged(object? sender, SizeChangedEventArgs e)
        {
            UpdateIndicator(false);
        }

        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            // Layout can run before the queued selection update; preserve its animation.
            UpdateIndicator(_animateSelection);
        }

        private void OnOrientationChanged()
        {
            _animateSelection = false;
            UpdateItemsPanel();
            Dispatcher.UIThread.Post(() => UpdateIndicator(false), DispatcherPriority.Render);
        }

        private void UpdateItemsPanel()
        {
            ItemsPanel = new FuncTemplate<Panel?>(() => Orientation == Orientation.Horizontal
                ? new UniformGrid { Rows = 1 }
                : new UniformGrid { Columns = 1 });
        }

        private void UpdateIndicatorTransitions()
        {
            if (_indicatorTransform == null)
                return;

            _indicatorTransitions = new Transitions
            {
                new DoubleTransition
                {
                    Property = TranslateTransform.XProperty,
                    Duration = TimeSpan.FromSeconds(AnimationDuration),
                    Easing = new CubicEaseOut()
                },
                new DoubleTransition
                {
                    Property = TranslateTransform.YProperty,
                    Duration = TimeSpan.FromSeconds(AnimationDuration),
                    Easing = new CubicEaseOut()
                }
            };
            _indicatorTransform.Transitions = _indicatorTransitions;
        }

        private void UpdateIndicator(bool animate)
        {
            if (_indicator == null || _indicatorTransform == null || _itemsPresenter == null ||
                _indicator.Parent is not Visual indicatorParent)
                return;

            var index = SelectedIndex;
            if (index < 0 || index >= ItemCount || ContainerFromIndex(index) is not Control container)
            {
                _indicator.IsVisible = false;
                _indicatorBounds = null;
                _animateSelection = false;
                return;
            }

            var position = container.TranslatePoint(new Point(0, 0), indicatorParent);
            if (position == null || container.Bounds.Width <= 0 || container.Bounds.Height <= 0)
                return;

            var bounds = new Rect(position.Value, container.Bounds.Size);
            if (_indicatorBounds == bounds)
            {
                _animateSelection = false;
                return;
            }

            var wasVisible = _indicator.IsVisible && _indicatorBounds.HasValue;
            _animateSelection = false;
            _indicatorBounds = bounds;
            _indicator.IsVisible = true;
            _indicatorTransform.Transitions = animate && wasVisible ? _indicatorTransitions : null;
            _indicator.Width = bounds.Width;
            _indicator.Height = bounds.Height;
            _indicatorTransform.X = bounds.X;
            _indicatorTransform.Y = bounds.Y;
            _indicatorTransform.Transitions = _indicatorTransitions;
        }
    }
}