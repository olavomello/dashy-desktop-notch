using System.Globalization;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Dashy.App;
using Dashy.Core.Notch;
using Dashy.Desktop.Shell;

namespace Dashy.Desktop.Panel;

/// <summary>The open notch: clock and module icons on the left, the chosen module on the right.</summary>
internal sealed partial class PanelView : UserControl
{
    private readonly Dictionary<ModuleKind, (INotchModule Module, RadioButton Tab)> _modules = [];

    public PanelView()
    {
        InitializeComponent();
        AddHandler(PointerPressedEvent, (_, _) => Mascot.Wake(), RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, (_, _) => Mascot.Wake(), RoutingStrategies.Tunnel);
        NoticeButton.Click += (_, _) => NoticeArea.IsVisible = false;
    }

    public void Add(INotchModule module)
    {
        var tab = new RadioButton { Classes = { "tab" }, Content = new Icon { Kind = module.Icon } };
        ToolTip.SetTip(tab, module.Name);
        AutomationProperties.SetName(tab, module.Name);
        tab.IsCheckedChanged += (_, _) =>
        {
            if (tab.IsChecked == true)
            {
                ModuleArea.Content = module.View;
            }
        };
        _modules.Add(module.Kind, (module, tab));
        Tabs.Children.Add(tab);
        if (_modules.Count == 1)
        {
            tab.IsChecked = true;
        }
    }

    public void Select(ModuleKind kind) => _modules[kind].Tab.IsChecked = true;

    /// <summary>Shows the face for what is going on now.</summary>
    /// <param name="own">What the notch itself asks for, besides the modules.</param>
    public void ShowMood(MascotMood? own) =>
        Mascot.Show(MascotMoods.Choose([.. _modules.Values.Select(m => m.Module.Mood).Append(own).OfType<MascotMood>()]));

    /// <summary>Shows a face for a moment.</summary>
    public void React(MascotMood mood) => Mascot.React(mood);

    public void SetAwake(bool isAwake) => Mascot.SetAwake(isAwake);

    /// <summary>Tells the user that something went wrong, until they close it.</summary>
    public void Notify(string text) => (NoticeText.Text, NoticeArea.IsVisible) = (text, true);

    public void ShowTime(DateTime now)
    {
        ClockText.Text = now.ToString("t", CultureInfo.CurrentCulture);
        DateText.Text = now.ToString("ddd, MMM d", Strings.Culture);
    }
}
