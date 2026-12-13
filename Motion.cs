using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FastbootEnhance
{
    /// <summary>
    /// The motion of the approved design (Dec 2026), in Storyboards and easing functions:
    /// the side rail's Glow Tabs line that glides to the current page, the page transition
    /// (a fade and a 16px slide), and the dialogs' enter and exit. Purely visual: nothing here
    /// changes what a page or a dialog does.
    /// </summary>
    static class Motion
    {
        static readonly IEasingFunction EaseOut = new CubicEase { EasingMode = EasingMode.EaseOut };
        static readonly IEasingFunction EaseIn = new CubicEase { EasingMode = EasingMode.EaseIn };
        static readonly IEasingFunction Spring = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.3 };

        const double PageSlide = 16;

        /// <summary>Windows' "Show animations" switch is off: everything jumps to its end state.</summary>
        static bool ReducedMotion => !SystemParameters.ClientAreaAnimation;

        /// <summary>Wires the rail of <paramref name="tabs"/> (the NavRail style): Glow Tabs and page transitions.</summary>
        public static void AttachNav(TabControl tabs)
        {
            bool first = true;
            tabs.Loaded += delegate
            {
                tabs.Dispatcher.BeginInvoke(new Action(delegate { moveGlow(tabs, false); }),
                    System.Windows.Threading.DispatcherPriority.Loaded);
            };
            tabs.SizeChanged += delegate { moveGlow(tabs, false); };
            tabs.SelectionChanged += (sender, e) =>
            {
                // Inner tab controls bubble their own SelectionChanged up through this one.
                if (e.OriginalSource != tabs)
                    return;
                moveGlow(tabs, !first);
                if (!first)
                    enterPage(tabs);
                first = false;
            };
        }

        static void moveGlow(TabControl tabs, bool animate)
        {
            if (tabs.Template == null)
                return;
            Canvas canvas = tabs.Template.FindName("PART_Glow", tabs) as Canvas;
            Border line = tabs.Template.FindName("PART_GlowLine", tabs) as Border;
            if (canvas == null || line == null)
                return;
            FrameworkElement item = tabs.ItemContainerGenerator.ContainerFromItem(tabs.SelectedItem) as FrameworkElement;
            if (item == null || !item.IsVisible || !canvas.IsVisible)
            {
                line.BeginAnimation(UIElement.OpacityProperty, null);
                line.Opacity = 0;
                return;
            }

            Point at;
            try
            {
                at = item.TransformToAncestor(canvas).Transform(new Point(0, 0));
            }
            catch (InvalidOperationException)
            {
                return;
            }
            // The line sits inside the item's 32px pill, 10px from its top and bottom.
            double top = at.Y + 1 + 10;
            double height = Math.Max(8, item.ActualHeight - 2 - 20);

            if (!animate || ReducedMotion)
            {
                line.BeginAnimation(Canvas.TopProperty, null);
                line.BeginAnimation(FrameworkElement.HeightProperty, null);
                line.BeginAnimation(UIElement.OpacityProperty, null);
                Canvas.SetTop(line, top);
                line.Height = height;
                line.Opacity = 1;
                return;
            }

            Duration glide = TimeSpan.FromMilliseconds(280);
            line.BeginAnimation(Canvas.TopProperty, new DoubleAnimation(top, glide) { EasingFunction = Spring });
            line.BeginAnimation(FrameworkElement.HeightProperty, new DoubleAnimation(height, glide) { EasingFunction = EaseOut });
            line.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(160)));
        }

        static void enterPage(TabControl tabs)
        {
            FrameworkElement host = tabs.Template == null ? null : tabs.Template.FindName("PART_SelectedContentHost", tabs) as FrameworkElement;
            if (host == null || ReducedMotion)
                return;
            TranslateTransform shift = host.RenderTransform as TranslateTransform;
            if (shift == null || shift.IsFrozen)
                host.RenderTransform = shift = new TranslateTransform();

            Duration time = TimeSpan.FromMilliseconds(240);
            // FlowDirection mirrors the transform, so in Arabic the page slides in from the other side.
            shift.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(PageSlide, 0, time) { EasingFunction = EaseOut });
            host.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, time) { EasingFunction = EaseOut });
        }

        /// <summary>
        /// A dialog's enter (fade, rise from 0.96 scale) and exit (fade, 0.98 scale). Call after
        /// InitializeComponent; the window's content is what moves, so the window itself must
        /// be transparent (AllowsTransparency), as the app's dialogs are.
        /// </summary>
        public static void AttachDialog(Window window)
        {
            FrameworkElement content = window.Content as FrameworkElement;
            if (content == null)
                return;
            ScaleTransform scale = new ScaleTransform(1, 1);
            content.RenderTransformOrigin = new Point(0.5, 0.5);
            content.RenderTransform = scale;

            window.Loaded += delegate
            {
                if (ReducedMotion)
                    return;
                Duration time = TimeSpan.FromMilliseconds(220);
                content.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, time) { EasingFunction = EaseOut });
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.96, 1, time) { EasingFunction = Spring });
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.96, 1, time) { EasingFunction = Spring });
            };

            bool leaving = false, left = false;
            // While it fades out the dialog has already been answered: a second click or key
            // press then must not change the answer.
            window.PreviewKeyDown += (sender, e) => { if (leaving) e.Handled = true; };
            // Hooked once the window exists, so it runs after the window's own Closing guards
            // (a running installer, a phone mid-session) and sees their e.Cancel.
            window.SourceInitialized += delegate { window.Closing += (sender, e) =>
            {
                if (left || e.Cancel || ReducedMotion || !window.IsLoaded)
                    return;
                e.Cancel = true;
                if (leaving)
                    return;
                leaving = true;
                content.IsHitTestVisible = false;
                Duration time = TimeSpan.FromMilliseconds(140);
                DoubleAnimation fade = new DoubleAnimation(0, time) { EasingFunction = EaseIn };
                fade.Completed += delegate
                {
                    left = true;
                    window.Close();
                    if (window.IsVisible)
                    {
                        // Something else kept the window open (a busy guard): show it again.
                        left = leaving = false;
                        content.IsHitTestVisible = true;
                        content.BeginAnimation(UIElement.OpacityProperty, null);
                        scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                        scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    }
                };
                content.BeginAnimation(UIElement.OpacityProperty, fade);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.98, time) { EasingFunction = EaseIn });
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.98, time) { EasingFunction = EaseIn });
            }; };
        }
    }
}
