using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using WPFDevelopers.Avalonia;

namespace WPFDevelopers.Demo.DemoPages
{
    public partial class ThemeDemo : UserControl
    {
        private List<ColorOption> _colorOptions = new();
        private bool _isInitializingLanguage;

        public ThemeDemo()
        {
            InitializeComponent();
            UpdateLanguageSelection();
            InitializeColorOptions();
        }

        protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnAttachedToVisualTree(e);
            DemoLanguageManager.Instance.PropertyChanged += OnLanguageChanged;
            ThemeManager.Instance.ThemeChanged += UpdateThemeSwitch;
            UpdateLanguageSelection();
            UpdateThemeSwitch(ThemeManager.Instance.ActualTheme);
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            DemoLanguageManager.Instance.PropertyChanged -= OnLanguageChanged;
            ThemeManager.Instance.ThemeChanged -= UpdateThemeSwitch;
            base.OnDetachedFromVisualTree(e);
        }

        private void OnLanguageChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Item[]")
                UpdateLanguageSelection();
        }

        private void UpdateLanguageSelection()
        {
            _isInitializingLanguage = true;
            LanguageComboBox.SelectedIndex = LanguageManager.Instance.CurrentCulture.TwoLetterISOLanguageName switch
            {
                "zh" => 0,
                "ko" => 2,
                _ => 1
            };
            _isInitializingLanguage = false;
        }

        private void OnLanguageSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (_isInitializingLanguage ||
                LanguageComboBox.SelectedItem is not ComboBoxItem { Tag: string cultureName })
                return;

            var culture = new CultureInfo(cultureName);
            DemoLanguageManager.Instance.ChangeLanguage(culture);
        }

        private void InitializeColorOptions()
        {
            _colorOptions = new List<ColorOption>
            {
                new() { Name = "默认主题色", Color = new SolidColorBrush(Color.FromRgb(64, 158, 255)), ColorCode = "#409EFF" },
                new() { Name = "玫瑰红", Color = new SolidColorBrush(Color.FromRgb(255, 3, 62)), ColorCode = "#FF033E" },
                new() { Name = "薰衣草紫", Color = new SolidColorBrush(Color.FromRgb(162, 27, 252)), ColorCode = "#A21BFC" },
                new() { Name = "珊瑚橙", Color = new SolidColorBrush(Color.FromRgb(254, 148, 38)), ColorCode = "#FE9426" },
                new() { Name = "草绿色", Color = new SolidColorBrush(Color.FromRgb(0, 176, 80)), ColorCode = "#00B050" },
                new() { Name = "樱花粉", Color = new SolidColorBrush(Color.FromRgb(255, 0, 127)), ColorCode = "#FF007F" }
            };

            var primaryColor = ThemeManager.Instance.PrimaryColor;
            foreach (var colorOption in _colorOptions)
            {
                colorOption.IsSelected = Color.Parse(colorOption.ColorCode) == primaryColor;
            }

            var itemsControl = this.FindControl<ItemsControl>("ColorItemsControl");
            if (itemsControl != null)
            {
                itemsControl.ItemsSource = _colorOptions;
            }
        }

        private void UpdateThemeSwitch(ThemeMode actualTheme) =>
            ThemeSwitch.IsChecked = actualTheme == ThemeMode.Dark;

        private void OnThemeSwitchClick(object? sender, RoutedEventArgs e)
        {
            var app = Application.Current
                ?? throw new InvalidOperationException("The application is not initialized.");
            app.SetTheme(ThemeSwitch.IsChecked == true ? ThemeMode.Dark : ThemeMode.Light);
        }

        private void OnColorRadioButtonChecked(object? sender, RoutedEventArgs e)
        {
            if (sender is RadioButton rb && rb.IsChecked == true && rb.Tag is ColorOption selectedColor)
            {
                ThemeManager.Instance.PrimaryColor = Color.Parse(selectedColor.ColorCode);
            }
        }
    }

    public class ColorOption
    {
        public string Name { get; set; } = string.Empty;
        public IBrush Color { get; set; } = Brushes.Transparent;
        public string ColorCode { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }
}
