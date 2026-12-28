using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Dashy.Core.Notch;
using Dashy.Desktop.Panel;

namespace Dashy.Desktop.Tests;

public sealed class MascotTests(HeadlessApp app) : IClassFixture<HeadlessApp>
{
    [Fact]
    public Task Plays_with_the_pointer_and_gets_angry_when_poked() => app.Run(() =>
    {
        var mascot = new MascotView(new MascotLife(TimeProvider.System, new Random(1))) { Width = 80, Height = 80 };
        var window = new Window { Width = 300, Height = 200, Content = mascot };
        window.Show();
        mascot.SetAwake(true);

        Poke();
        Assert.Contains(mascot.Shown, MascotLife.Playful);
        for (var i = 1; i < MascotLife.Pokes; i++)
        {
            Poke();
        }

        Assert.Equal(MascotMood.Angry, mascot.Shown);
        window.Close();

        void Poke()
        {
            window.MouseMove(new(150, 100), RawInputModifiers.None);
            window.MouseMove(new(5, 5), RawInputModifiers.None);
        }
    });
}
