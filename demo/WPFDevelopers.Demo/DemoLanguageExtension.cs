using System;
using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace WPFDevelopers.Demo
{
    public sealed class DemoLanguageExtension : MarkupExtension
    {
        public string Key { get; set; } = string.Empty;

        public override object ProvideValue(IServiceProvider serviceProvider)
        {
            if (string.IsNullOrWhiteSpace(Key))
                throw new InvalidOperationException("A demo language resource key is required.");

            return new Binding
            {
                Source = DemoLanguageManager.Instance,
                Path = $"[{Key}]"
            };
        }
    }
}
