using System.Windows.Controls;

namespace Dashy.App.Modules;

internal sealed partial class FocusActivity : UserControl
{
    public FocusActivity() => InitializeComponent();

    public void Show(string text) => Remaining.Text = text;
}
