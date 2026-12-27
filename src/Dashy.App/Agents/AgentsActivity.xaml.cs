using System.Windows.Controls;

namespace Dashy.App.Agents;

internal sealed partial class AgentsActivity : UserControl
{
    public AgentsActivity() => InitializeComponent();

    public void Show(string text) => Waiting.Text = text;
}
