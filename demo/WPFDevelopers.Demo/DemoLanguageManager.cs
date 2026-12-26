using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using WPFDevelopers.Avalonia;

namespace WPFDevelopers.Demo
{
    internal sealed class DemoLanguageManager : INotifyPropertyChanged
    {
        private static readonly Lazy<DemoLanguageManager> LazyInstance = new(() => new DemoLanguageManager());
        private readonly ResourceManager _resourceManager = new(
            "WPFDevelopers.Demo.Languages.DemoLanguage",
            typeof(DemoLanguageManager).Assembly) { IgnoreCase = true };
        private readonly ConditionalWeakTable<AvaloniaObject, Dictionary<AvaloniaProperty, LocalizedValue>> _localizedValues = new();
        private readonly List<WeakReference<AvaloniaObject>> _elements = new();
        private readonly List<(string Key, Regex Pattern)> _patterns = new();
        private readonly Dictionary<string, string> _argumentSources = new(StringComparer.Ordinal);
        private bool _initialized;

        private DemoLanguageManager()
        {
            var resources = _resourceManager.GetResourceSet(CultureInfo.InvariantCulture, true, false)
                ?? throw new MissingManifestResourceException("The neutral demo language resource is missing.");
            foreach (DictionaryEntry entry in resources)
            {
                var key = (string)entry.Key;
                foreach (var culture in new[] { CultureInfo.InvariantCulture,
                             CultureInfo.GetCultureInfo("en-US"), CultureInfo.GetCultureInfo("ko-KR") })
                {
                    if (_resourceManager.GetString(key, culture) is { } translation)
                        _argumentSources.TryAdd(translation, key);
                }
                if (!Regex.IsMatch(key, @"\{\d+\}"))
                    continue;

                var pattern = Regex.Replace(Regex.Escape(key), @"\\\{(\d+)}", "(?<g$1>.*?)");
                _patterns.Add((key, new Regex("^" + pattern + "$", RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(100))));
            }
            _patterns.Sort((left, right) => right.Key.Length.CompareTo(left.Key.Length));
        }

        public static DemoLanguageManager Instance => LazyInstance.Value;

        public string this[string name] => _resourceManager.GetString(name, LanguageManager.Instance.CurrentCulture)
            ?? throw new InvalidOperationException($"The demo language resource '{name}' is missing.");

        public event PropertyChangedEventHandler? PropertyChanged;

        public void Initialize()
        {
            if (_initialized)
                return;

            _initialized = true;
            LanguageManager.Instance.PropertyChanged += OnLanguageChanged;
            Control.LoadedEvent.AddClassHandler<Control>(OnControlLoaded, RoutingStrategies.Direct);
        }

        public void ChangeLanguage(CultureInfo cultureInfo) => LanguageManager.Instance.ChangeLanguage(cultureInfo);

        public string TranslateText(string text)
        {
            ArgumentNullException.ThrowIfNull(text);
            return GetTranslation(text) ?? text;
        }

        private string? GetTranslation(string text)
        {
            if (text.Contains('\n'))
            {
                var translated = false;
                var lines = Regex.Replace(text, @"[^\r\n]+", line =>
                {
                    var value = GetTranslation(line.Value);
                    translated |= value != null;
                    return value ?? line.Value;
                });
                return translated ? lines : null;
            }

            var key = Regex.Replace(text, @"\s+", " ").Trim();
            if (key.Length == 0)
                return null;

            var culture = LanguageManager.Instance.CurrentCulture;
            var translation = _resourceManager.GetString(key, culture);
            if (translation != null)
                return translation;

            foreach (var (resourceKey, pattern) in _patterns)
            {
                var match = pattern.Match(key);
                if (!match.Success)
                    continue;

                translation = this[resourceKey];
                return Regex.Replace(translation, @"\{(\d+)\}", placeholder =>
                {
                    var argument = match.Groups["g" + placeholder.Groups[1].Value].Value;
                    return GetTranslation(argument) ??
                        (_argumentSources.TryGetValue(argument, out var source) ? this[source] : argument);
                });
            }
            return null;
        }

        private void OnLanguageChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(LanguageManager.CurrentCulture))
                return;

            if (!Dispatcher.UIThread.CheckAccess())
            {
                Dispatcher.UIThread.Post(UpdateLanguage);
                return;
            }
            UpdateLanguage();
        }

        private void UpdateLanguage()
        {
            // Refresh Avalonia indexer bindings and retain the existing demo notifications.
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            for (var index = _elements.Count - 1; index >= 0; index--)
            {
                if (!_elements[index].TryGetTarget(out var element))
                {
                    _elements.RemoveAt(index);
                    continue;
                }
                foreach (var (property, value) in _localizedValues.GetOrCreateValue(element).ToArray())
                    ApplyTranslation(element, property, value);
            }
        }

        private void OnControlLoaded(Control control, RoutedEventArgs e)
        {
            if (IsWithinExample(control))
                LocalizeTree(control);
        }

        private static bool IsWithinExample(Control control)
        {
            for (StyledElement? current = control; current != null;
                 current = current.Parent ?? current.TemplatedParent as StyledElement ??
                     (current as Popup)?.PlacementTarget ?? (current as ContextMenu)?.PlacementTarget)
            {
                if (current is ComboBoxItem { Tag: string tag } &&
                    tag is "zh-CN" or "en-US" or "ko-KR")
                    return false;
                if (current.GetType().Namespace == "WPFDevelopers.Demo.DemoPages")
                    return true;
            }
            return false;
        }

        public void LocalizeTree(AvaloniaObject root)
        {
            ArgumentNullException.ThrowIfNull(root);
            var pending = new Stack<AvaloniaObject>();
            var visited = new HashSet<AvaloniaObject>();
            pending.Push(root);
            while (pending.TryPop(out var element))
            {
                if (!visited.Add(element) ||
                    element is ComboBoxItem { Tag: "zh-CN" or "en-US" or "ko-KR" })
                    continue;

                LocalizeElement(element);
                if (element is Control { ContextMenu: { } menu })
                    pending.Push(menu);
                if (element is Control control && ToolTip.GetTip(control) is AvaloniaObject tip)
                    pending.Push(tip);
                if (element is DataGrid grid)
                    foreach (var column in grid.Columns)
                        pending.Push(column);
                if (element is ILogical logical)
                    foreach (var child in logical.GetLogicalChildren().OfType<AvaloniaObject>())
                        pending.Push(child);
                if (element is Visual visual)
                    foreach (var child in visual.GetVisualChildren())
                        pending.Push(child);
                if (element is TextBlock { Inlines: { } inlines } && !element.IsSet(TextBlock.TextProperty))
                    foreach (var inline in inlines)
                        pending.Push(inline);
                if (element is Span span)
                    foreach (var inline in span.Inlines)
                        pending.Push(inline);
                foreach (var property in AvaloniaPropertyRegistry.Instance.GetRegistered(element.GetType())
                             .Where(property => property.Name is "CheckedContent" or "UncheckedContent" or "TitleBar" or "TitleBarLayout"))
                    if (element.GetValue(property) is AvaloniaObject content)
                        pending.Push(content);
            }
        }

        private void LocalizeElement(AvaloniaObject element)
        {
            // TextPresenter renders editable input; only the surrounding labels are localized.
            if (element is global::Avalonia.Controls.Presenters.TextPresenter)
                return;

            if (!_localizedValues.TryGetValue(element, out _))
            {
                _localizedValues.Add(element, new());
                _elements.Add(new(element));
                element.PropertyChanged += OnElementPropertyChanged;
            }

            var registry = AvaloniaPropertyRegistry.Instance;
            foreach (var property in registry.GetRegistered(element.GetType())
                         .Concat(registry.GetRegisteredAttached(element.GetType()))
                         .Concat(registry.GetRegisteredDirect(element.GetType())).Distinct())
            {
                if (IsTextProperty(element, property))
                    LocalizeProperty(element, property);
            }
        }

        private static bool IsTextProperty(AvaloniaObject element, AvaloniaProperty property)
        {
            if (property.IsReadOnly ||
                property.Name == "Text" && element is TextBox or ComboBox or AutoCompleteBox)
                return false;

            return property == ToolTip.TipProperty || property == global::Avalonia.Automation.AutomationProperties.NameProperty ||
                property.Name is "Content" or "Header" or "Text" or "Title" or "Watermark" or
                    "PlaceholderText" or "Description" or "Label" or "CheckedContent" or "UncheckedContent";
        }

        private void OnElementPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (sender is not AvaloniaObject element || !IsTextProperty(element, e.Property))
                return;

            var values = _localizedValues.GetOrCreateValue(element);
            if (values.TryGetValue(e.Property, out var value) && value.IsApplying)
                return;

            LocalizeProperty(element, e.Property);
        }

        private void LocalizeProperty(AvaloniaObject element, AvaloniaProperty property)
        {
            var values = _localizedValues.GetOrCreateValue(element);
            if (element.GetValue(property) is not string source)
            {
                values.Remove(property);
                return;
            }
            if (values.TryGetValue(property, out var value) && source == value.Applied)
                return;
            if (GetTranslation(source) == null)
            {
                values.Remove(property);
                return;
            }
            value = new LocalizedValue(source);
            values[property] = value;
            ApplyTranslation(element, property, value);
        }

        private void ApplyTranslation(AvaloniaObject element, AvaloniaProperty property, LocalizedValue value)
        {
            value.Applied = TranslateText(value.Source);
            value.IsApplying = true;
            try
            {
                element.SetCurrentValue(property, value.Applied);
            }
            finally
            {
                value.IsApplying = false;
            }
        }

        private sealed class LocalizedValue(string source)
        {
            public string Source { get; } = source;
            public string Applied { get; set; } = source;
            public bool IsApplying { get; set; }
        }
    }
}
