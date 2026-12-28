using System.Windows;
using System.Windows.Controls;
using Dashy.App.Hosting;

namespace Dashy.App.Panel;

/// <summary>Takes the place of every module until the user updates.</summary>
internal sealed partial class UpdateView : UserControl
{
    private readonly UpdateSession _update;

    public UpdateView(UpdateSession update)
    {
        InitializeComponent();
        _update = update;
        _update.Changed += (_, _) => Refresh();
        UpdateButton.Click += async (_, _) => await _update.InstallAsync();
        LaterButton.Click += (_, _) => _update.Postpone();
        Refresh();
    }

    private void Refresh()
    {
        var hasFailed = _update.Step == UpdateStep.Failed;
        (TitleText.Text, BodyText.Text) = _update.Step switch
        {
            UpdateStep.Installing => (Strings.UpdatingTitle, Strings.UpdatingText),
            UpdateStep.Failed => (Strings.UpdateFailedTitle, Strings.UpdateFailedText),
            _ => (Strings.UpdateTitle, string.Format(Strings.Culture, Strings.UpdateText, _update.Version)),
        };
        UpdateButton.Content = hasFailed ? Strings.UpdateRetry : Strings.UpdateNow;
        LaterButton.Visibility = hasFailed ? Visibility.Visible : Visibility.Collapsed;
        Buttons.Visibility = _update.Step == UpdateStep.Installing ? Visibility.Collapsed : Visibility.Visible;
    }
}
