using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Dashy.App.Modules;

/// <summary>Moving bars that say music is playing. They animate only while visible, at a low frame rate.</summary>
internal sealed class MusicBars : StackPanel
{
    private const int FramesPerSecond = 20;
    private static readonly double[] Seconds = [0.42, 0.31, 0.53, 0.37];

    public MusicBars()
    {
        Orientation = Orientation.Horizontal;
        Height = 14;
        foreach (var _ in Seconds)
        {
            var bar = new Rectangle
            {
                Width = 2.5,
                Margin = new Thickness(1, 0, 1, 0),
                RadiusX = 1,
                RadiusY = 1,
                RenderTransform = new ScaleTransform(1, 0.35),
                RenderTransformOrigin = new Point(0.5, 0.5),
            };
            bar.SetResourceReference(Shape.FillProperty, "Accent");
            Children.Add(bar);
        }

        IsVisibleChanged += (_, _) => Animate(IsVisible && SystemParameters.ClientAreaAnimation);
    }

    private void Animate(bool isRunning)
    {
        for (var i = 0; i < Seconds.Length; i++)
        {
            var animation = new DoubleAnimation(0.25, 1, TimeSpan.FromSeconds(Seconds[i]))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            Timeline.SetDesiredFrameRate(animation, FramesPerSecond);
            ((Rectangle)Children[i]).RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, isRunning ? animation : null);
        }
    }
}
