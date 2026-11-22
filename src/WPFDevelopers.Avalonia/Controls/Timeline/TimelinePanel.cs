using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace WPFDevelopers.Avalonia.Controls
{
    public class TimelinePanel : Panel
    {
        private readonly List<TimelineItem> _items = new();
        private readonly ConnectorVisual _connectors;
        private Timeline? _owner;
        private double _before;
        private double _after;
        private bool _splitCrossAxis;

        public TimelinePanel()
        {
            // Panel.Render is sealed; keep connectors outside the generated item collection.
            _connectors = new ConnectorVisual(this) { IsHitTestVisible = false, ZIndex = -1 };
            VisualChildren.Add(_connectors);
        }

        protected override void ChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            base.ChildrenChanged(sender, e);
            if (!VisualChildren.Contains(_connectors))
                VisualChildren.Add(_connectors);
        }

        internal void InvalidateConnectors()
        {
            _connectors.InvalidateVisual();
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            _owner = this.FindAncestorOfType<Timeline>();
            _items.Clear();
            if (_owner == null)
                return default;

            foreach (var child in Children)
            {
                if (child is TimelineItem { IsVisible: true } item)
                    _items.Add(item);
            }
            if (_owner.Reverse)
                _items.Reverse();

            var hasStart = false;
            var hasEnd = false;
            for (var i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var position = item.Position;
                if (position == TimelineItemPosition.Auto)
                    position = _owner.Mode == TimelineMode.End ||
                        (_owner.Mode == TimelineMode.Alternate && i % 2 != 0)
                        ? TimelineItemPosition.End : TimelineItemPosition.Start;
                item.UpdateLayout(_owner.Orientation, position);
                hasStart |= position == TimelineItemPosition.Start || item.Label != null || item.LabelTemplate != null;
                hasEnd |= position == TimelineItemPosition.End || item.Label != null || item.LabelTemplate != null;
            }
            _splitCrossAxis = hasStart && hasEnd;
            _before = 0;
            _after = 0;
            var vertical = _owner.Orientation == Orientation.Vertical;
            var length = 0.0;
            var constraint = vertical ? new Size(availableSize.Width, double.PositiveInfinity) : availableSize;
            if (!vertical && _items.Count > 0 && double.IsFinite(availableSize.Width))
                constraint = constraint.WithWidth(Math.Max(0,
                    (availableSize.Width - _owner.ItemSpacing * (_items.Count - 1)) / _items.Count));
            foreach (var item in _items)
            {
                item.ApplyTemplate();
                var layout = item.LayoutPanel;
                if (layout != null)
                    layout.SplitCrossAxis = _splitCrossAxis;
                item.Measure(constraint);
                if (layout != null)
                {
                    _before = Math.Max(_before, layout.Before);
                    _after = Math.Max(_after, layout.After);
                }
                length += vertical ? item.DesiredSize.Height : item.DesiredSize.Width;
            }
            length += Math.Max(0, _items.Count - 1) * _owner.ItemSpacing;
            var cross = _splitCrossAxis ? 2 * Math.Max(_before, _after) : _before + _after;
            return vertical ? new Size(cross, length) : new Size(length, cross);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_owner == null)
                return finalSize;

            var vertical = _owner.Orientation == Orientation.Vertical;
            var cross = vertical ? finalSize.Width : finalSize.Height;
            var axis = _splitCrossAxis ? cross / 2 : (_before > _after ? cross - _after : _before);
            var desiredLength = 0.0;
            foreach (var item in _items)
                desiredLength += vertical ? item.DesiredSize.Height : item.DesiredSize.Width;
            desiredLength += Math.Max(0, _items.Count - 1) * _owner.ItemSpacing;
            var extra = !vertical && _items.Count > 0 ? Math.Max(0, finalSize.Width - desiredLength) / _items.Count : 0;
            var offset = 0.0;
            foreach (var item in _items)
            {
                if (item.LayoutPanel != null)
                {
                    item.LayoutPanel.AxisOffset = axis - (vertical ? item.Margin.Left : item.Margin.Top);
                    item.LayoutPanel.InvalidateArrange();
                }
                var length = (vertical ? item.DesiredSize.Height : item.DesiredSize.Width) + extra;
                item.Arrange(vertical ? new Rect(0, offset, finalSize.Width, length)
                    : new Rect(offset, 0, length, finalSize.Height));
                offset += length + _owner.ItemSpacing;
            }
            _connectors.Arrange(new Rect(finalSize));
            InvalidateConnectors();
            return finalSize;
        }

        private void RenderConnectors(DrawingContext context)
        {
            if (_owner?.LineBrush == null || _owner.LineThickness <= 0)
                return;

            var vertical = _owner.Orientation == Orientation.Vertical;
            for (var i = 1; i < _items.Count; i++)
            {
                var previous = _items[i - 1];
                var current = _items[i];
                if (previous.LayoutPanel is not { } previousLayout || current.LayoutPanel is not { } currentLayout ||
                    !previous.IsVisible || !current.IsVisible)
                    continue;

                var start = previousLayout.TranslatePoint(previousLayout.DotCenter, this);
                var end = currentLayout.TranslatePoint(currentLayout.DotCenter, this);
                if (start == null || end == null)
                    continue;

                var startGap = (vertical ? previousLayout.DotSize.Height : previousLayout.DotSize.Width) / 2 + 2;
                var endGap = (vertical ? currentLayout.DotSize.Height : currentLayout.DotSize.Width) / 2 + 2;
                var from = start.Value + (vertical ? new Vector(0, startGap) : new Vector(startGap, 0));
                var to = end.Value - (vertical ? new Vector(0, endGap) : new Vector(endGap, 0));
                if (vertical ? to.Y <= from.Y : to.X <= from.X)
                    continue;

                var pen = new Pen(_owner.LineBrush, _owner.LineThickness,
                    current.IsLoading || previous.IsLoading ? DashStyle.Dash : null);
                context.DrawLine(pen, from, to);
            }
        }

        private sealed class ConnectorVisual : Control
        {
            private readonly TimelinePanel _panel;

            public ConnectorVisual(TimelinePanel panel)
            {
                _panel = panel;
            }

            public override void Render(DrawingContext context)
            {
                base.Render(context);
                _panel.RenderConnectors(context);
            }
        }
    }
}
