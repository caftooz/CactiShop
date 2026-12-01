using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace CactiShop.Desktop.Views;

public sealed class SmoothScrollViewer : ScrollViewer
{
    private static readonly DependencyProperty AnimatedOffsetProperty = DependencyProperty.Register(
        "AnimatedOffset", typeof(double), typeof(SmoothScrollViewer),
        new PropertyMetadata(0d, OnAnimatedOffsetChanged));

    private double? _wheelTarget;

    protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
    {
        base.OnPreviewMouseWheel(e);
        var lines = SystemParameters.WheelScrollLines;
        if (e.Handled || e.Delta == 0 || lines == 0 || ScrollableHeight <= 0) return;

        var distance = lines < 0 ? ViewportHeight : 24d * lines;
        var target = Math.Clamp((_wheelTarget ?? VerticalOffset) - e.Delta / 120d * distance, 0, ScrollableHeight);
        e.Handled = true;
        if (!SystemParameters.ClientAreaAnimation)
        {
            ScrollToVerticalOffset(target);
            return;
        }

        _wheelTarget = target;
        var animation = new DoubleAnimation(VerticalOffset, target, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        animation.Completed += (_, _) => StopAnimation();
        BeginAnimation(AnimatedOffsetProperty, animation, HandoffBehavior.SnapshotAndReplace);
    }

    protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
    {
        StopAnimation();
        base.OnPreviewMouseDown(e);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        StopAnimation();
        base.OnPreviewKeyDown(e);
    }

    public SmoothScrollViewer()
    {
        Unloaded += (_, _) => StopAnimation();
    }

    private static void OnAnimatedOffsetChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (SmoothScrollViewer)sender;
        if (viewer._wheelTarget.HasValue) viewer.ScrollToVerticalOffset((double)e.NewValue);
    }

    private void StopAnimation()
    {
        if (!_wheelTarget.HasValue) return;
        _wheelTarget = null;
        BeginAnimation(AnimatedOffsetProperty, null);
    }
}
