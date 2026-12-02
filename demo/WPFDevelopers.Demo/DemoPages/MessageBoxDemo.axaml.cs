using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using WPFDevelopers.Avalonia;
using WPFDevelopers.Avalonia.Controls;

namespace WPFDevelopers.Demo.DemoPages
{
    public partial class MessageBoxDemo : UserControl
    {
        public MessageBoxDemo()
        {
            InitializeComponent();
            var language = DemoLanguageManager.Instance;
            var msgBoxInfoBtn = this.FindControl<Button>("MsgBoxInfoBtn");
            if (msgBoxInfoBtn != null) msgBoxInfoBtn.Click += (_, _) => MessageBox.Show(
                language.TranslateText("This is an information message."), language.TranslateText("Information"),
                MessageBoxImage.Information, GetOwnerWindow());

            var msgBoxWarningBtn = this.FindControl<Button>("MsgBoxWarningBtn");
            if (msgBoxWarningBtn != null) msgBoxWarningBtn.Click += (_, _) => MessageBox.Show(
                language.TranslateText("This is a warning message."), language.TranslateText("Warning"),
                MessageBoxImage.Warning, GetOwnerWindow());

            var msgBoxErrorBtn = this.FindControl<Button>("MsgBoxErrorBtn");
            if (msgBoxErrorBtn != null) msgBoxErrorBtn.Click += (_, _) => MessageBox.Show(
                language.TranslateText("An error has occurred."), language.TranslateText("Error"),
                MessageBoxImage.Error, GetOwnerWindow());


            var msgBoxQuestionBtn = this.FindControl<Button>("MsgBoxQuestionBtn");
            if (msgBoxQuestionBtn != null) msgBoxQuestionBtn.Click += (_, _) => MessageBox.Show(
                language.TranslateText("Are you sure?"), language.TranslateText("Question"),
                MessageBoxButton.YesNo, MessageBoxImage.Question, GetOwnerWindow());

            var msgBoxYesNoCancelBtn = this.FindControl<Button>("MsgBoxYesNoCancelBtn");
            if (msgBoxYesNoCancelBtn != null) msgBoxYesNoCancelBtn.Click += async (_, _) =>
            {
                var result = await MessageBox.Show(
                    language.TranslateText("Do you want to save changes?"), language.TranslateText("Confirm"),
                    MessageBoxButton.YesNoCancel, MessageBoxImage.Question, GetOwnerWindow());
                if (result == MessageBoxResult.Yes)
                {
                    Toast.Push(language.TranslateText($"Result: {result}"), ToastIcon.Info);
                }
            };
        }

        private Window? GetOwnerWindow()
        {
            if (TopLevel.GetTopLevel(this) is Window visualRoot)
            {
                return visualRoot;
            }

            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                return desktop.MainWindow;
            }

            return null;
        }
    }
}
